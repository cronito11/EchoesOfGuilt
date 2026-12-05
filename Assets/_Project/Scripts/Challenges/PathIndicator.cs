/*
 * Program:        Echoes of Guilt
 * File:           PathIndicator.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    UI for the path mini-game: timer, path and mistake markers, START/END rings, tracing dot and
 *                 device-aware prompts.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 */
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Uses the same ResultMarker components and radial timer style as the other challenges.</summary>
public sealed class PathIndicator : MonoBehaviour
{
    // GUI: instruction and status lines, path counter and mistake counter of the path panel.
    [Header("Texts")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text mistakesText;
    // GUI: radial timer fill with the remaining seconds.
    [Header("Global timer")]
    [SerializeField] private Image timerFill;
    [SerializeField] private TMP_Text timerText;
    // GUI: one ResultMarker per required path and per allowed mistake.
    [Header("Reusable markers")]
    [SerializeField] private ResultMarker[] pathMarkers;
    [SerializeField] private ResultMarker[] mistakeMarkers;
    // GUI: START / END rings and the dot that follows the player's cursor.
    [Header("Optional endpoint rings and tracing dot")]
    [SerializeField] private RectTransform startMarker;
    [SerializeField] private RectTransform endMarker;
    [SerializeField] private RectTransform cursorMarker;
    [Header("Optional general Animator")]
    [Tooltip("Triggers: Ready, Hit, Miss, Complete, Failed")]
    [SerializeField] private Animator feedbackAnimator;
    private int oldPaths, oldMistakes;
    /// <summary>Device-aware prompt currently shown.</summary>
    // Device-dependent prompts are re-rendered when the player switches mouse / keyboard / gamepad.
    private enum Prompt { None, Ready, Tracing, StartHint }
    private Prompt prompt;
    private static readonly int Hit = Animator.StringToHash("Hit");
    private static readonly int Miss = Animator.StringToHash("Miss");

    /// <summary>Checks that enough path and mistake markers are assigned.</summary>
    public bool ValidateSetup(int paths, int mistakes)
    {
        return Validate(pathMarkers, paths, "path") & Validate(mistakeMarkers, mistakes, "mistake");
    }
    /// <summary>Resets the panel and shows the markers and timer for a new challenge.</summary>
    public void Prepare(int paths, int mistakes, float duration)
    {
        ResetVisual();
        PrepareMarkers(pathMarkers, paths);
        PrepareMarkers(mistakeMarkers, mistakes);
        SetPaths(0, paths);
        SetMistakes(0, mistakes);
        SetTime(duration, duration);
    }
    /// <summary>Updates the radial timer fill and seconds text.</summary>
    public void SetTime(float remaining, float duration)
    {
        if (timerFill != null) timerFill.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        if (timerText != null) timerText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, remaining))}s";
    }
    /// <summary>Marks completed paths and updates the path counter.</summary>
    public void SetPaths(int completed, int required)
    {
        Refresh(pathMarkers, required, completed);
        for (int i = oldPaths; i < completed; i++) pathMarkers[i].Play(Hit);
        oldPaths = completed;
        if (progressText != null) progressText.text = $"PATHS {completed} / {required}";
    }
    /// <summary>Marks used mistakes and updates the mistake counter.</summary>
    public void SetMistakes(int used, int allowed)
    {
        int marked = Mathf.Min(used, allowed);
        Refresh(mistakeMarkers, allowed, marked);
        for (int i = oldMistakes; i < marked; i++) mistakeMarkers[i].Play(Miss);
        if (used > allowed && used > oldMistakes)
            for (int i = 0; i < allowed; i++) mistakeMarkers[i].Play(Miss);
        oldMistakes = used;
        if (mistakesText != null)
            mistakesText.text = allowed == 0 ? "No mistakes allowed" : $"{marked} / {allowed}";
    }
    /// <summary>Places the START and END rings on the route.</summary>
    public void SetEndpoints(RectTransform area, Vector2 start, Vector2 end)
    {
        Place(startMarker, area, start);
        Place(endMarker, area, end);
        if (startMarker != null) startMarker.gameObject.SetActive(true);
        if (endMarker != null) endMarker.gameObject.SetActive(true);
    }
    /// <summary>Moves the tracing dot, or hides it.</summary>
    public void SetCursor(RectTransform area, Vector2 point, bool visible)
    {
        if (cursorMarker == null) return;
        cursorMarker.gameObject.SetActive(visible);
        if (visible) Place(cursorMarker, area, point);
    }
    /// <summary>Shows the ready prompt and plays the Ready animation.</summary>
    public void ShowReady()
    {
        ShowPrompt(Prompt.Ready);
        Play("Ready");
    }
    /// <summary>Shows the prompt used while tracing.</summary>
    public void ShowTracing() => ShowPrompt(Prompt.Tracing);
    /// <summary>Reminds the player how to start tracing.</summary>
    public void ShowStartHint() => ShowPrompt(Prompt.StartHint);

    /// <summary>Listens for device changes so prompts can update.</summary>
    private void OnEnable() => InputDeviceTracker.Changed += OnSchemeChanged;
    /// <summary>Stops listening for device changes.</summary>
    private void OnDisable() => InputDeviceTracker.Changed -= OnSchemeChanged;
    /// <summary>Redraws the current prompt for the new device.</summary>
    private void OnSchemeChanged(InputScheme _) { if (prompt != Prompt.None) ShowPrompt(prompt); }

    /// <summary>Shows a prompt with text that matches the player's current device.</summary>
    private void ShowPrompt(Prompt next)
    {
        InputScheme scheme = InputDeviceTracker.Current;
        string instruction = (next, scheme) switch
        {
            (Prompt.Ready, InputScheme.Keyboard) => "Hold Space, steer with WASD / arrows.",
            (Prompt.Ready, InputScheme.Gamepad) => "Hold A, steer with stick / D-pad.",
            (Prompt.Ready, _) => "Hold START and trace to END.",
            (Prompt.Tracing, InputScheme.Keyboard) => "Hold Space. Stay inside the lines.",
            (Prompt.Tracing, InputScheme.Gamepad) => "Hold A. Stay inside the lines.",
            (Prompt.Tracing, _) => "Keep holding. Stay inside the lines.",
            (Prompt.StartHint, InputScheme.Keyboard) => "Hold Space to begin.",
            (Prompt.StartHint, InputScheme.Gamepad) => "Hold A to begin.",
            _ => "Press and hold the START circle.",
        };
        string status = next switch
        {
            Prompt.Ready => "READY",
            Prompt.Tracing => "KEEP GOING",
            _ => "START HERE",
        };
        Message(instruction, status);
        prompt = next;
    }
    /// <summary>Shows why the attempt failed and plays the Miss animation.</summary>
    public void ShowMistake(string reason)
    {
        Message(reason, "TRY AGAIN");
        Play("Miss");
    }
    /// <summary>Shows the path-complete message.</summary>
    public void ShowPathComplete()
    {
        Message("Get ready for the next path.", "PATH COMPLETE");
        Play("Hit");
    }
    /// <summary>Shows the final result message and animation.</summary>
    public void ShowResult(bool success)
    {
        Message(string.Empty, success ? "CONTROL REGAINED" : "FOCUS LOST");
        Play(success ? "Complete" : "Failed");
    }
    /// <summary>Freezes or resumes the animator and markers.</summary>
    public void SetPaused(bool paused)
    {
        if (feedbackAnimator != null) feedbackAnimator.speed = paused ? 0f : 1f;
        PauseMarkers(pathMarkers, paused);
        PauseMarkers(mistakeMarkers, paused);
    }
    /// <summary>Hides markers, rings and texts and resets the animator.</summary>
    public void ResetVisual()
    {
        oldPaths = oldMistakes = 0;
        if (feedbackAnimator != null)
        {
            feedbackAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            feedbackAnimator.speed = 1f;
            if (CanAnimate()) { feedbackAnimator.Rebind(); feedbackAnimator.Update(0f); }
        }
        PrepareMarkers(pathMarkers, 0);
        PrepareMarkers(mistakeMarkers, 0);
        if (startMarker != null) startMarker.gameObject.SetActive(false);
        if (endMarker != null) endMarker.gameObject.SetActive(false);
        if (cursorMarker != null) cursorMarker.gameObject.SetActive(false);
        Message(string.Empty, string.Empty);
        if (progressText != null) progressText.text = string.Empty;
        if (mistakesText != null) mistakesText.text = string.Empty;
        SetTime(0f, 1f);
    }
    /// <summary>Sets the instruction and status texts.</summary>
    private void Message(string instruction, string status)
    {
        prompt = Prompt.None;
        if (instructionText != null) instructionText.text = instruction;
        if (statusText != null) statusText.text = status;
    }
    /// <summary>Moves a marker to a point in the drawing area's local space.</summary>
    private static void Place(RectTransform marker, RectTransform area, Vector2 point)
    {
        if (marker != null) marker.position = area.TransformPoint(point);
    }
    /// <summary>True if the feedback animator can play triggers.</summary>
    private bool CanAnimate() => feedbackAnimator != null && feedbackAnimator.isActiveAndEnabled &&
        feedbackAnimator.runtimeAnimatorController != null;
    /// <summary>Fires one animator trigger after clearing the others.</summary>
    private void Play(string trigger)
    {
        if (!CanAnimate()) return;
        foreach (AnimatorControllerParameter parameter in feedbackAnimator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                feedbackAnimator.ResetTrigger(parameter.nameHash);
        feedbackAnimator.SetTrigger(trigger);
    }
    /// <summary>Logs an error if a marker array has fewer entries than needed.</summary>
    private bool Validate(ResultMarker[] markers, int count, string label)
    {
        for (int i = 0; i < count; i++)
        {
            if (markers == null || i >= markers.Length || markers[i] == null)
            {
                Debug.LogError($"{name}: assign the first {count} {label} markers without empty entries.", this);
                return false;
            }
        }
        return true;
    }
    /// <summary>Shows the first markers and resets them all.</summary>
    private static void PrepareMarkers(ResultMarker[] markers, int visible)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visible);
            markers[i].ResetVisual();
        }
    }
    /// <summary>Shows the first markers and fills in the marked ones.</summary>
    private static void Refresh(ResultMarker[] markers, int visible, int marked)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visible);
            markers[i].SetMarked(i < visible && i < marked);
        }
    }
    /// <summary>Pauses or resumes every marker's animation.</summary>
    private static void PauseMarkers(ResultMarker[] markers, bool paused)
    {
        if (markers == null) return;
        foreach (ResultMarker marker in markers) marker?.SetPaused(paused);
    }
}
