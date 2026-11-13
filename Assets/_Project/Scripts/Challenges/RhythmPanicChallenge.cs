/*
 * Program:        Echoes of Guilt
 * File:           RhythmPanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Panic mini-game: click when the shrinking ring lines up with the target, several times in a row.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rhythm mini-game: click when the ring lines up with the target, several times in a row.</summary>
public sealed class RhythmPanicChallenge : PanicChallenge
{
    /// <summary>Internal step of the challenge.</summary>
    private enum Phase
    {
        Timing,
        HitFeedback,
        ResultFeedback
    }

    // GUI: the indicator is the visual, the button is the click area, and progress text shows "hits / required".
    [Header("UI")]
    [SerializeField] private RhythmIndicator indicator;
    [SerializeField] private Button targetButton;
    [SerializeField] private TMP_Text progressText;

    [Header("Timing")]
    [SerializeField, Min(1)] private int requiredHits = 3;
    [SerializeField, Min(0.1f)] private float beatDuration = 1.2f;
    [SerializeField, Min(0.01f)] private float timingTolerance = 0.2f;

    [Header("Feedback")]
    [SerializeField, Min(0f)] private float hitFeedbackDuration = 0.3f;
    [SerializeField, Min(0.1f)] private float resultFeedbackDuration = 0.5f;

    private Phase phase;
    private int completedHits;

    private float beatStartedAt;
    private float feedbackEndsAt;
    private bool finalSuccess;

    // RemainingTime comes from PanicChallenge and uses unscaled time.
    private float BeatElapsed => beatStartedAt - RemainingTime;

    /// <summary>Validates setup, hooks the button and starts the first beat.</summary>
    protected override void OnBegin()
    {
        if (!ValidateSetup())
        {
            Complete(false);
            return;
        }

        completedHits = 0;
        finalSuccess = false;

        targetButton.onClick.AddListener(HandleClick);
        OnTimeChanged += HandleTimeChanged;

        UpdateProgress();
        BeginBeat();
    }

    /// <summary>Checks references and that the timer is long enough for every beat.</summary>
    private bool ValidateSetup()
    {
        if (indicator == null || targetButton == null)
        {
            Debug.LogError(
                "Rhythm challenge: assign the indicator and button.",
                this
            );

            return false;
        }

        if (requiredHits < 1 ||
            beatDuration <= 0f ||
            timingTolerance <= 0f ||
            timingTolerance >= beatDuration ||
            hitFeedbackDuration < 0f ||
            resultFeedbackDuration <= 0f)
        {
            Debug.LogError(
                "Rhythm challenge: check the timing settings.",
                this
            );

            return false;
        }

        // Reserve enough time for every beat and its feedback.
        float minimumDuration =
            requiredHits * (beatDuration + timingTolerance) +
            (requiredHits - 1) * hitFeedbackDuration +
            resultFeedbackDuration;

        if (RemainingTime <= minimumDuration)
        {
            Debug.LogError(
                $"Challenge duration must exceed " +
                $"{minimumDuration:F1} seconds.",
                this
            );

            return false;
        }

        return true;
    }

    /// <summary>Starts a new beat: resets the ring and enables the button.</summary>
    private void BeginBeat()
    {
        phase = Phase.Timing;
        beatStartedAt = RemainingTime;

        indicator.ResetVisual();
        targetButton.interactable = true;
    }

    /// <summary>Moves between beat, hit feedback and result feedback as time passes.</summary>
    private void HandleTimeChanged(float remaining)
    {
        switch (phase)
        {
            case Phase.Timing:
                UpdateBeat();
                break;

            case Phase.HitFeedback:
                if (remaining <= feedbackEndsAt)
                    BeginBeat();
                break;

            case Phase.ResultFeedback:
                if (remaining <= feedbackEndsAt)
                    Complete(finalSuccess);
                break;
        }
    }

    /// <summary>Shrinks the ring, shows Ready in the timing window, and fails if it is missed.</summary>
    private void UpdateBeat()
    {
        float elapsed = BeatElapsed;

        indicator.SetProgress(elapsed / beatDuration);

        if (elapsed > beatDuration + timingTolerance)
        {
            ShowResult(false);
            return;
        }

        bool isReady =
            Mathf.Abs(elapsed - beatDuration) <= timingTolerance;

        RhythmIndicatorState nextState = isReady
            ? RhythmIndicatorState.Ready
            : RhythmIndicatorState.Waiting;

        if (indicator.State != nextState)
            indicator.SetState(nextState);
    }

    /// <summary>Checks click timing: counts a hit if on time, otherwise fails.</summary>
    private void HandleClick()
    {
        if (!CanAcceptInput || phase != Phase.Timing)
            return;

        float error = Mathf.Abs(BeatElapsed - beatDuration);

        if (error > timingTolerance)
        {
            ShowResult(false);
            return;
        }

        completedHits++;
        UpdateProgress();

        if (completedHits >= requiredHits)
        {
            ShowResult(true);
            return;
        }

        phase = Phase.HitFeedback;
        feedbackEndsAt = RemainingTime - hitFeedbackDuration;

        targetButton.interactable = false;
        indicator.SetState(RhythmIndicatorState.Hit);
    }

    /// <summary>Shows COMPLETE or MISSED and disables the button.</summary>
    private void ShowResult(bool success)
    {
        phase = Phase.ResultFeedback;
        finalSuccess = success;
        feedbackEndsAt = RemainingTime - resultFeedbackDuration;

        targetButton.interactable = false;

        indicator.SetState(
            success
                ? RhythmIndicatorState.Complete
                : RhythmIndicatorState.Miss
        );
    }

    /// <summary>Updates the progress text.</summary>
    private void UpdateProgress()
    {
        if (progressText != null)
            progressText.text = $"{completedHits} / {requiredHits}";
    }

    /// <summary>Unhooks the timer and button.</summary>
    protected override void OnStopped()
    {
        OnTimeChanged -= HandleTimeChanged;

        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(HandleClick);
            targetButton.interactable = false;
        }
    }

    /// <summary>Resets progress and visuals for reuse.</summary>
    protected override void OnReset()
    {
        completedHits = 0;
        finalSuccess = false;

        if (indicator != null)
            indicator.ResetVisual();

        UpdateProgress();
    }
}