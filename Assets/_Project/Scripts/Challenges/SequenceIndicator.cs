/*
 * Program:        Echoes of Guilt
 * File:           SequenceIndicator.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    UI for the sequence mini-game: timer, step, round and mistake markers, and device-aware
 *                 prompts.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 */
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>Sequence presentation; reuses ResultMarker from Rhythm.</summary>
public sealed class SequenceIndicator : MonoBehaviour
{
    // GUI: radial timer, step dots, round checks, mistake Xs and the instruction/status texts.
    [Header("Global countdown")]
    [SerializeField] private Image timerFill;
    [SerializeField] private TMP_Text timerText;
    [Header("Pattern progress - dots, no symbols")]
    [SerializeField] private ResultMarker[] stepMarkers;
    [SerializeField] private TMP_Text stepText;
    [Header("Completed rounds - checks")]
    [SerializeField] private ResultMarker[] roundMarkers;
    [SerializeField] private TMP_Text roundsText;
    [Header("Tolerated mistakes - Xs")]
    [SerializeField] private ResultMarker[] mistakeMarkers;
    [SerializeField] private TMP_Text mistakesText;
    [Header("Instructions")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text statusText;
    [Header("Optional feedback")]
    [Tooltip("Triggers: Watch, Ready, Hit, Miss, RoundComplete, Complete, Failed.")]
    [SerializeField] private Animator feedbackAnimator;

    private int previousRounds;
    private int previousMistakes;
    private static readonly int Hit = Animator.StringToHash("Hit");
    private static readonly int Miss = Animator.StringToHash("Miss");

    /// <summary>Checks that enough step, round and mistake markers are assigned.</summary>
    public bool ValidateSetup(int length, int rounds, int mistakes)
    {
        return ValidateMarkers(stepMarkers, length, "step") &
               ValidateMarkers(roundMarkers, rounds, "round") &
               ValidateMarkers(mistakeMarkers, mistakes, "mistake");
    }

    /// <summary>Resets the panel and shows the markers and timer for a new challenge.</summary>
    public void Prepare(int length, int rounds, int mistakes, float duration)
    {
        ResetVisual();
        PrepareMarkers(stepMarkers, length);
        PrepareMarkers(roundMarkers, rounds);
        PrepareMarkers(mistakeMarkers, mistakes);
        SetSteps(0, length);
        SetRounds(0, rounds);
        SetMistakes(0, mistakes);
        SetTime(duration, duration);
    }

    /// <summary>Updates the radial timer fill and seconds text.</summary>
    public void SetTime(float remaining, float duration)
    {
        if (timerFill != null)
            timerFill.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        if (timerText != null) timerText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, remaining))}s";
    }

    /// <summary>Updates the step dots for the current pattern.</summary>
    public void SetSteps(int completed, int length)
    {
        Refresh(stepMarkers, length, completed);
        if (stepText != null) stepText.text = $"STEP {completed} / {length}";
    }

    /// <summary>Marks completed rounds and updates the round counter.</summary>
    public void SetRounds(int completed, int required)
    {
        Refresh(roundMarkers, required, completed);
        for (int i = previousRounds; i < completed; i++)
            roundMarkers[i].Play(Hit);
        previousRounds = completed;
        if (roundsText != null) roundsText.text = $"{completed} / {required}";
    }

    /// <summary>Marks used mistakes and updates the mistake counter.</summary>
    public void SetMistakes(int used, int allowed)
    {
        int marked = Mathf.Min(used, allowed);
        Refresh(mistakeMarkers, allowed, marked);
        for (int i = previousMistakes; i < marked; i++)
            mistakeMarkers[i].Play(Miss);
        if (used > allowed && used > previousMistakes)
            for (int i = 0; i < allowed; i++) mistakeMarkers[i].Play(Miss);
        previousMistakes = used;
        if (mistakesText != null)
            mistakesText.text = allowed == 0 ? "No mistakes allowed" : $"{marked} / {allowed}";
    }

    /// <summary>Shows the watch prompt while the pattern plays.</summary>
    public void ShowWatch()
    {
        SetMessage("Watch the pattern.", "WATCH");
        Play("Watch");
    }

    /// <summary>Shows the repeat prompt with text that matches the player's current device.</summary>
    public void ShowInput()
    {
        string how = InputDeviceTracker.Current switch
        {
            InputScheme.Keyboard => "Repeat with arrow keys / WASD.",
            InputScheme.Gamepad => "Repeat with D-pad / stick.",
            _ => "Click to repeat the pattern.",
        };
        SetMessage(how, "YOUR TURN");
        Play("Ready");
    }

    /// <summary>Plays the Hit animation.</summary>
    public void ShowHit() => Play("Hit");

    /// <summary>Shows the try-again message and plays the Miss animation.</summary>
    public void ShowMistake()
    {
        SetMessage("Watch the same pattern again.", "TRY AGAIN");
        Play("Miss");
    }

    /// <summary>Shows the pattern-complete message.</summary>
    public void ShowRoundComplete()
    {
        SetMessage("Get ready for the next pattern.", "PATTERN COMPLETE");
        Play("RoundComplete");
    }

    /// <summary>Shows the final result message and animation.</summary>
    public void ShowResult(bool success)
    {
        SetMessage(string.Empty, success ? "CONTROL REGAINED" : "FOCUS LOST");
        Play(success ? "Complete" : "Failed");
    }

    /// <summary>Freezes or resumes the animator and markers.</summary>
    public void SetFeedbackPaused(bool paused)
    {
        if (feedbackAnimator != null) feedbackAnimator.speed = paused ? 0f : 1f;
        PauseMarkers(stepMarkers, paused);
        PauseMarkers(roundMarkers, paused);
        PauseMarkers(mistakeMarkers, paused);
    }

    /// <summary>Hides markers and texts and resets the animator.</summary>
    public void ResetVisual()
    {
        previousRounds = previousMistakes = 0;
        if (feedbackAnimator != null)
        {
            feedbackAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            feedbackAnimator.speed = 1f;
            if (CanAnimate())
            {
                feedbackAnimator.Rebind();
                feedbackAnimator.Update(0f);
            }
        }
        PrepareMarkers(stepMarkers, 0);
        PrepareMarkers(roundMarkers, 0);
        PrepareMarkers(mistakeMarkers, 0);
        SetTime(0f, 1f);
        SetMessage(string.Empty, string.Empty);
        if (stepText != null) stepText.text = string.Empty;
        if (roundsText != null) roundsText.text = string.Empty;
        if (mistakesText != null) mistakesText.text = string.Empty;
    }

    /// <summary>Sets the instruction and status texts.</summary>
    private void SetMessage(string instruction, string status)
    {
        if (instructionText != null) instructionText.text = instruction;
        if (statusText != null) statusText.text = status;
    }

    /// <summary>True if the feedback animator can play triggers.</summary>
    private bool CanAnimate() => feedbackAnimator != null &&
        feedbackAnimator.isActiveAndEnabled && feedbackAnimator.runtimeAnimatorController != null;

    /// <summary>Fires one animator trigger after clearing the others.</summary>
    private void Play(string trigger)
    {
        if (!CanAnimate()) return;
        // Reset other trigger parameters so feedback cannot leak into a later phase.
        foreach (AnimatorControllerParameter parameter in feedbackAnimator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                feedbackAnimator.ResetTrigger(parameter.nameHash);
        feedbackAnimator.SetTrigger(trigger);
    }

    /// <summary>Logs an error if a marker array has fewer entries than needed.</summary>
    private bool ValidateMarkers(ResultMarker[] markers, int required, string label)
    {
        for (int i = 0; i < required; i++)
        {
            if (markers == null || i >= markers.Length || markers[i] == null)
            {
                Debug.LogError($"{name}: assign at least {required} {label} markers, without empty slots.", this);
                return false;
            }
        }
        return true;
    }

    /// <summary>Shows the first markers and resets them all.</summary>
    private static void PrepareMarkers(ResultMarker[] markers, int visibleCount)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visibleCount);
            markers[i].ResetVisual();
        }
    }

    /// <summary>Shows the first markers and fills in the marked ones.</summary>
    private static void Refresh(ResultMarker[] markers, int visibleCount, int markedCount)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visibleCount);
            markers[i].SetMarked(i < visibleCount && i < markedCount);
        }
    }

    /// <summary>Pauses or resumes every marker's animation.</summary>
    private static void PauseMarkers(ResultMarker[] markers, bool paused)
    {
        if (markers == null) return;
        foreach (ResultMarker marker in markers) marker?.SetPaused(paused);
    }
}
