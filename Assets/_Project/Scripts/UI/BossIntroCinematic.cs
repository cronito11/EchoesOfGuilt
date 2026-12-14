/*
 * Program:        Echoes of Guilt
 * File:           BossIntroCinematic.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Cutscene framing for the boss intro: camera zoom, letterbox bars, skip hint and skip key.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-19  Yu-Hsuan Chen  Add boss intro cinematic
 */
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
// External code: VContainer (hadashiA, MIT) - injects TimeManager so the cinematic follows the game's pause.
using VContainer;

/// <summary>Turns the boss intro into a short cutscene with camera zoom, letterbox bars and a skip hint.</summary>
public sealed class BossIntroCinematic : MonoBehaviour, IFrameTick
{
    private const float HintBlinkSpeed = 1.5f;
    private const float HintFadeIn = 0.3f;

    /// <summary>Stage of the intro cinematic.</summary>
    private enum Phase { Waiting, ZoomIn, Hold, ZoomOut, Done }

    [Header("References")]
    [SerializeField] private BossController boss;
    [Tooltip("Cameras whose field of view zooms together (e.g. Main Camera and its Overlay camera).")]
    [SerializeField] private Camera[] cameras;
    [Tooltip("Point the camera moves toward. Empty = the boss.")]
    [SerializeField] private Transform focus;
    [Tooltip("HUD objects to hide during the intro (e.g. HUD, PlayerHud).")]
    [SerializeField] private GameObject[] hudRoots;

    [Header("Zoom")]
    [SerializeField, Range(1f, 90f)] private float zoomFov = 18f;
    [SerializeField] private Vector3 focusOffset = new(0f, 0.5f, 0f);
    [Tooltip("How far the camera slides toward the focus on X/Y (0 = stays put, 1 = centred on it). Z is kept.")]
    [SerializeField, Range(0f, 1f)] private float focusAmount = 0.6f;
    [SerializeField, Min(0.01f)] private float zoomInTime = 1.2f;

    [Header("Zoom out")]
    [Tooltip("Seconds before the intro ends that the camera starts zooming back out.")]
    [SerializeField, Min(0.01f)] private float zoomOutTime = 1.5f;
    [Tooltip("Zoom-out length after the player skips.")]
    [SerializeField, Min(0.01f)] private float skipOutroTime = 0.6f;

    [Header("Letterbox (built in the scene)")]
    [Tooltip("CanvasGroup on the letterbox Canvas (or its root). Hidden outside the intro.")]
    [SerializeField] private CanvasGroup letterboxRoot;
    [Tooltip("Top bar. Set its Pivot Y to 1 so it grows down from the top edge.")]
    [SerializeField] private RectTransform topBar;
    [Tooltip("Bottom bar. Set its Pivot Y to 0 so it grows up from the bottom edge.")]
    [SerializeField] private RectTransform bottomBar;
    [Tooltip("Skip hint text (e.g. inside the bottom bar). Blinks during the intro.")]
    [SerializeField] private TMP_Text hint;

    private TimeManager timeManager;
    private Phase phase = Phase.Waiting;
    private float phaseTime;
    private float outDuration;
    private float outStartBlend;
    private float blend; // 0 = normal view, 1 = full cutscene framing
    private bool skipped;

    private Vector3 startPosition;
    private Vector3 zoomPosition;
    private float[] startFovs;
    private readonly List<CanvasGroup> huds = new();

    private Color hintColor = Color.white;
    private InputAction ownSkipAction;

    private Transform Rig => cameras != null && cameras.Length > 0 && cameras[0] != null ? cameras[0].transform : null;

    // VContainer calls this after creation.
    /// <summary>Receives the tick manager.</summary>
    [Inject]
    public void Construct(TimeManager timeManager) => this.timeManager = timeManager;

    /// <summary>Hides the letterbox and creates the skip input.</summary>
    private void Awake()
    {
        if (hint != null) hintColor = hint.color;
        SetLetterboxVisible(false);
        ownSkipAction = new InputAction("SkipIntro", InputActionType.Button);
        ownSkipAction.AddBinding("<Keyboard>/space");
        ownSkipAction.AddBinding("<Keyboard>/enter");
        ownSkipAction.AddBinding("<Gamepad>/buttonSouth");
    }

    /// <summary>Listens for the boss intro.</summary>
    private void Start()
    {
        if (boss == null || timeManager == null || Rig == null)
        {
            Debug.LogWarning($"{nameof(BossIntroCinematic)} needs a boss and a camera, and must be injected by MainScope.", this);
            enabled = false;
            return;
        }
        if (letterboxRoot == null || topBar == null || bottomBar == null || hint == null)
            Debug.LogWarning($"{nameof(BossIntroCinematic)}: assign Letterbox Root, Top Bar, Bottom Bar and Hint; missing parts are skipped.", this);
        timeManager.RegisterFrame(this);
        boss.IntroStarted += Begin;
        if (boss.InIntro) Begin();
    }

    /// <summary>Unsubscribes and restores the view if the scene ends mid-cutscene.</summary>
    private void OnDestroy()
    {
        if (boss != null) boss.IntroStarted -= Begin;
        if (timeManager != null) timeManager.UnregisterFrame(this);
        if (phase is Phase.ZoomIn or Phase.Hold or Phase.ZoomOut) Restore();
        ownSkipAction?.Dispose();
    }

    /// <summary>Intro started: remember the view, hide the HUD and start zooming in.</summary>
    private void Begin()
    {
        if (phase != Phase.Waiting) return;

        var rig = Rig;
        startPosition = rig.position;
        var target = (focus != null ? focus.position : boss.transform.position) + focusOffset;
        zoomPosition = new Vector3(
            Mathf.Lerp(startPosition.x, target.x, focusAmount),
            Mathf.Lerp(startPosition.y, target.y, focusAmount),
            startPosition.z);
        startFovs = new float[cameras.Length];
        for (var i = 0; i < cameras.Length; i++)
            startFovs[i] = cameras[i] != null ? cameras[i].fieldOfView : 0f;

        CollectHuds();
        SetLetterboxVisible(true);
        ownSkipAction?.Enable();
        SetPhase(Phase.ZoomIn);
        Apply();
    }

    /// <summary>Advances the cutscene (scaled time, so it freezes while paused).</summary>
    public void Tick(float deltaTime)
    {
        if (phase is Phase.Waiting or Phase.Done) return;
        phaseTime += deltaTime;

        if (phase is Phase.ZoomIn or Phase.Hold)
        {
            if (!skipped && ownSkipAction != null && ownSkipAction.WasPressedThisFrame() && !timeManager.IsPaused)
            {
                skipped = true;
                boss.SkipIntro();
                BeginZoomOut(skipOutroTime);
            }
            else if (!boss.InIntro)
            {
                BeginZoomOut(skipOutroTime); // intro ended early (or was too short for a full zoom-out)
            }
            else if (boss.IntroRemaining <= zoomOutTime)
            {
                BeginZoomOut(Mathf.Max(0.01f, boss.IntroRemaining));
            }
        }

        switch (phase)
        {
            case Phase.ZoomIn:
                blend = Smooth(phaseTime / zoomInTime);
                if (phaseTime >= zoomInTime) SetPhase(Phase.Hold);
                break;
            case Phase.Hold:
                blend = 1f;
                break;
            case Phase.ZoomOut:
                blend = outStartBlend * (1f - Smooth(phaseTime / outDuration));
                if (phaseTime >= outDuration) Finish();
                break;
        }
        if (phase != Phase.Done) Apply();
    }

    /// <summary>Starts easing the camera back out.</summary>
    private void BeginZoomOut(float duration)
    {
        outDuration = duration;
        outStartBlend = blend;
        SetPhase(Phase.ZoomOut);
        ownSkipAction?.Disable();
    }

    /// <summary>Restores everything and ends the cinematic.</summary>
    private void Finish()
    {
        Restore();
        SetPhase(Phase.Done);
    }

    /// <summary>Puts the camera, HUD and UI back to normal.</summary>
    private void Restore()
    {
        blend = 0f;
        var rig = Rig;
        if (rig != null) rig.position = startPosition;
        for (var i = 0; i < cameras.Length; i++)
            if (cameras[i] != null && startFovs != null) cameras[i].fieldOfView = startFovs[i];
        SetHudAlpha(1f);
        SetLetterboxVisible(false);
        ownSkipAction?.Disable();
    }

    /// <summary>Applies the current blend to the camera, bars, hint and HUD.</summary>
    private void Apply()
    {
        Rig.position = Vector3.Lerp(startPosition, zoomPosition, blend);
        for (var i = 0; i < cameras.Length; i++)
            if (cameras[i] != null) cameras[i].fieldOfView = Mathf.Lerp(startFovs[i], zoomFov, blend);

        // Bars slide in, then fade out on the way back.
        var zoomingOut = phase == Phase.ZoomOut;
        var grow = zoomingOut ? 1f : blend;
        var alpha = zoomingOut ? blend : 1f;
        SetBarGrowth(topBar, grow);
        SetBarGrowth(bottomBar, grow);
        if (letterboxRoot != null) letterboxRoot.alpha = alpha;

        if (hint != null)
        {
            var blink = 0.6f + 0.4f * Mathf.Cos(phaseTime * HintBlinkSpeed * Mathf.PI * 2f);
            // Only once the bars are fully in (Hold), and gone as soon as they start leaving.
            var fadeIn = phase == Phase.Hold ? Mathf.Clamp01(phaseTime / HintFadeIn) : 0f;
            var hintAlpha = skipped ? 0f : fadeIn * blink;
            hint.color = WithAlpha(hintColor, hintColor.a * hintAlpha);
        }

        SetHudAlpha(1f - blend);
    }

    /// <summary>Switches phase and restarts its timer.</summary>
    private void SetPhase(Phase next)
    {
        phase = next;
        phaseTime = 0f;
    }

    // ---------- HUD ----------

    /// <summary>Finds or adds a CanvasGroup on every HUD root.</summary>
    private void CollectHuds()
    {
        huds.Clear();
        if (hudRoots == null) return;
        foreach (var go in hudRoots)
        {
            if (go == null) continue;
            if (!go.TryGetComponent(out CanvasGroup group))
                group = go.AddComponent<CanvasGroup>();
            huds.Add(group);
        }
    }

    /// <summary>Fades the HUD and blocks its input while hidden.</summary>
    // Alpha instead of SetActive, so the pause menu's resume can't bring the HUD back mid-cutscene.
    private void SetHudAlpha(float alpha)
    {
        foreach (var group in huds)
        {
            if (group == null) continue;
            group.alpha = alpha;
            var visible = alpha > 0.99f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }
    }

    // ---------- Letterbox ----------

    /// <summary>Shows or hides the letterbox.</summary>
    private void SetLetterboxVisible(bool visible)
    {
        if (letterboxRoot == null) return;
        letterboxRoot.gameObject.SetActive(visible);
        letterboxRoot.alpha = visible ? letterboxRoot.alpha : 0f;
        letterboxRoot.interactable = false;
        letterboxRoot.blocksRaycasts = false;
    }

    /// <summary>Grows a bar from its edge to its scene height.</summary>
    // Grows the bar from its edge (its pivot) up to the height set in the scene.
    private static void SetBarGrowth(RectTransform bar, float amount)
    {
        if (bar == null) return;
        var scale = bar.localScale;
        scale.y = amount;
        bar.localScale = scale;
    }

    /// <summary>The colour with a new alpha.</summary>
    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
}
