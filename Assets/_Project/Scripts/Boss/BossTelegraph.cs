/*
 * Program:        Echoes of Guilt
 * File:           BossTelegraph.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-04
 * Description:    Blinking warning area shown before a boss attack lands.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen               Add BossTelegraph
 *   2026-11-10  Yu-Hsuan Chen               Add Level1Boss telegraph and attack vfx
 *   2026-11-19  Chiayi Lin                  Fade the warning out on death and phase change
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 */
using UnityEngine;

/// <summary>Warning area that blinks faster as a boss attack gets closer.</summary>
public class BossTelegraph : MonoBehaviour, IFadeOutHandler
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Renderer rend;
    [SerializeField] private Color color = Color.red;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.15f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.6f;
    [SerializeField] private float blinkSpeedStart = 2f;
    [SerializeField] private float blinkSpeedEnd = 10f;
    [Tooltip("Pushes the quad behind the play plane so it does not cover characters.")]
    [SerializeField] private float zOffset = 0.1f;
    [SerializeField] private Transform referenceToScale;

    [Header("Particle FX (optional)")]
    [Tooltip("Child effect shown while the telegraph is active (e.g. a ring tracking the player).")]
    [SerializeField] private GameObject trackingFx;
    [Tooltip("Child effect swapped in by SwapToLockedFx (e.g. the ring after it locks). Keep it inactive in the prefab.")]
    [SerializeField] private GameObject lockedFx;

    private MaterialPropertyBlock block;
    private Color currentColor;
    private float duration;
    private float elapsed;
    private float phase;
    private bool searchedRenderer;
    private float lastAlpha;
    private float fadeStartAlpha;

    /// <summary>Shows the warning at a position and size.</summary>
    public void Show(Vector3 center, Vector3 size, float duration)
    {
        this.duration = Mathf.Max(0.01f, duration);
        elapsed = 0f;
        phase = 0f;
        currentColor = color;
        SetSize(size);
        SetCenter(center);
        Apply(minAlpha);

        // Restart after moving, so pooled reuse never streaks from the previous position.
        Restart(trackingFx);
        if (lockedFx != null)
            lockedFx.SetActive(false);
    }

    /// <summary>Moves the warning (e.g. to follow the player).</summary>
    public void SetCenter(Vector3 center) => transform.position = center + new Vector3(0f, 0f, zOffset);

    /// <summary>Sets the warning size, scaling its reference transform when configured.</summary>
    public void SetSize(Vector3 size)
    {
        if (referenceToScale != null)
            referenceToScale.localScale = new Vector3(size.x, size.y, 1f);
        else
            transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    /// <summary>Changes the warning colour (e.g. when it locks).</summary>
    public void SetColor(Color newColor) => currentColor = newColor;

    /// <summary>Switches from the tracking effect to the locked effect.</summary>
    public void SwapToLockedFx()
    {
        if (lockedFx == null)
            return;
        if (trackingFx != null)
            trackingFx.SetActive(false);
        Restart(lockedFx);
    }

    /// <summary>Restarts an effect by toggling it off and on.</summary>
    private static void Restart(GameObject fx)
    {
        if (fx == null)
            return;
        fx.SetActive(false);
        fx.SetActive(true);
    }

    /// <summary>Updates the blink; it speeds up and brightens so the player can read the timing.</summary>
    public void Tick(float deltaTime)
    {
        elapsed += deltaTime;
        var progress = Mathf.Clamp01(elapsed / duration);
        phase += deltaTime * Mathf.Lerp(blinkSpeedStart, blinkSpeedEnd, progress) * Mathf.PI * 2f;
        var blink = (Mathf.Sin(phase) + 1f) * 0.5f;
        Apply(Mathf.Lerp(minAlpha, maxAlpha, Mathf.Max(blink, progress * progress)));
    }

    /// <summary>Starts fading from the current alpha (the blink stops: the owner no longer ticks it).</summary>
    public void BeginFadeOut() => fadeStartAlpha = lastAlpha;

    /// <summary>Fades the quad toward transparent; the child particle effects are faded by the fader.</summary>
    public void TickFadeOut(float progress) => Apply(fadeStartAlpha * (1f - progress));

    /// <summary>Writes the colour with the given alpha to the quad.</summary>
    private void Apply(float alpha)
    {
        lastAlpha = alpha;
        // Only a quad (MeshRenderer) is tinted; particle renderers keep their own colours.
        if (rend == null && !searchedRenderer)
        {
            rend = GetComponentInChildren<MeshRenderer>();
            searchedRenderer = true;
        }
        if (rend == null) return;
        block ??= new MaterialPropertyBlock();
        rend.GetPropertyBlock(block);
        var c = currentColor;
        c.a = alpha;
        block.SetColor(BaseColorId, c);
        rend.SetPropertyBlock(block);
    }
}
