/*
 * Program:        Echoes of Guilt
 * File:           RhythmPanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-05
 * Description:    Rhythm panic mini-game: click or press Confirm when the shrinking ring meets the target, a set
 *                 number of times.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-27  Luis Eduardo Orjuela Rojas  Fixing panic attacks feedback, and rhytm UI updated
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-04  Siying Li                   Report mistakes for the wrong-input sound
 *   2026-12-05  Siying Li                   Add UI SFX and changed player charged attack sfx
 */
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Rhythm mini-game: press when the ring lines up with the target, several times in a row.</summary>
public class RhythmPanicChallenge : PanicChallenge
{
    /// <summary>Stage of the current beat.</summary>
    private enum Phase
    {
        Timing,
        AttemptFeedback,
        ResultFeedback
    }

    // GUI: the shrinking-ring indicator and the target button the player clicks.
    [Header("References")]
    [SerializeField] private RhythmIndicator indicator;
    [SerializeField] private Button targetButton;

    [Header("Keyboard / Gamepad")]
    [Tooltip("Challenge/Confirm: Space, Enter or the gamepad South button works like clicking the target.")]
    [SerializeField] private InputActionReference confirmAction;

    [Header("Challenge")]
    [SerializeField, Min(1)] private int requiredHits = 3;

    [Tooltip("Mistakes tolerated before failure. Zero fails on the first.")]
    [SerializeField, Min(0)] private int allowedMistakes = 3;

    [Header("Timing")]
    [SerializeField, Min(0.05f)] private float beatDuration = 1.2f;
    [SerializeField, Min(0.01f)] private float timingTolerance = 0.2f;

    [Header("Feedback Duration")]
    [SerializeField, Min(0f)] private float hitFeedbackDuration = 0.3f;
    [SerializeField, Min(0f)] private float missFeedbackDuration = 0.4f;
    [SerializeField, Min(0f)] private float resultFeedbackDuration = 0.6f;

    private Phase phase;
    private int successfulHits;
    private int mistakes;

    private float beatStartedAt;
    private float feedbackRemaining;
    private bool pendingSuccess;

    private float BeatElapsed => beatStartedAt - RemainingTime;

    /// <summary>Sets the rules before the challenge starts.</summary>
    // Future difficulty selection can call this before Begin().
    public void ConfigureRules(int hits, int toleratedMistakes)
    {
        if (IsRunning)
        {
            throw new InvalidOperationException(
                "Cannot change rhythm rules while running."
            );
        }

        if (hits < 1)
            throw new ArgumentOutOfRangeException(nameof(hits));

        if (toleratedMistakes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(toleratedMistakes)
            );
        }

        requiredHits = hits;
        allowedMistakes = toleratedMistakes;
    }

    /// <summary>Validates references, prepares the indicator, enables Confirm and starts the first beat.</summary>
    protected override void OnBegin()
    {
        if (indicator == null || targetButton == null)
        {
            Debug.LogError(
                $"{name}: Rhythm indicator and target button are required.",
                this
            );

            Complete(false);
            return;
        }

        requiredHits = Mathf.Max(1, requiredHits);
        allowedMistakes = Mathf.Max(0, allowedMistakes);
        beatDuration = Mathf.Max(0.05f, beatDuration);
        timingTolerance = Mathf.Clamp(
            timingTolerance,
            0.01f,
            beatDuration * 0.95f
        );

        successfulHits = 0;
        mistakes = 0;
        feedbackRemaining = 0f;
        pendingSuccess = false;

        indicator.Prepare(
            requiredHits,
            allowedMistakes,
            Duration
        );

        targetButton.onClick.RemoveListener(HandleClick);
        targetButton.onClick.AddListener(HandleClick);

        ChallengeInput.WarnIfMissing(this, confirmAction);
        ChallengeInput.SetEnabled(confirmAction, true);

        BeginBeat();
    }

    /// <summary>Runs the countdown, feedback delays and keyboard/gamepad presses each frame.</summary>
    public override void UnscaledTick(float deltaTime)
    {
        if (!IsRunning || !isActiveAndEnabled)
            return;

        indicator.SetFeedbackPaused(TimeManager.IsPaused);

        if (!CanAcceptInput)
            return;

        deltaTime = Mathf.Max(0f, deltaTime);

        // The result is already decided.
        // Freeze the countdown while its animation finishes.
        if (phase == Phase.ResultFeedback)
        {
            feedbackRemaining -= deltaTime;

            if (feedbackRemaining <= 0f)
                Complete(pendingSuccess);

            return;
        }

        // Global countdown continues during attempt feedback.
        base.UnscaledTick(deltaTime);

        if (!IsRunning)
            return;

        indicator.SetTime(RemainingTime, Duration);

        // OnTimeout may have started the final feedback.
        if (phase == Phase.ResultFeedback)
            return;

        if (phase == Phase.AttemptFeedback)
        {
            feedbackRemaining -= deltaTime;

            if (feedbackRemaining <= 0f)
                BeginBeat();

            return;
        }

        if (ChallengeInput.WasPressed(confirmAction))
        {
            HandleClick();

            if (!IsRunning || phase != Phase.Timing)
                return;
        }

        UpdateBeat();
    }

    /// <summary>Fails the challenge when time runs out.</summary>
    protected override void OnTimeout()
    {
        if (phase == Phase.ResultFeedback)
            return;

        indicator.SetTime(0f, Duration);
        BeginResult(false);
    }

    /// <summary>Starts a new beat and re-enables the target button.</summary>
    private void BeginBeat()
    {
        phase = Phase.Timing;
        beatStartedAt = RemainingTime;

        indicator.SetProgress(0f);
        indicator.SetState(RhythmIndicatorState.Waiting);

        // No Select(): keyboard/gamepad go through confirmAction, so Enter can't also submit the button.
        targetButton.interactable = true;
    }

    /// <summary>Shrinks the ring, shows Ready in the timing window, and counts a mistake if it is missed.</summary>
    private void UpdateBeat()
    {
        float elapsed = BeatElapsed;

        indicator.SetProgress(elapsed / beatDuration);

        if (elapsed > beatDuration + timingTolerance)
        {
            RegisterMistake();
            return;
        }

        bool ready =
            Mathf.Abs(elapsed - beatDuration) <= timingTolerance;

        indicator.SetState(
            ready
                ? RhythmIndicatorState.Ready
                : RhythmIndicatorState.Waiting
        );
    }

    /// <summary>Scores a press: a hit inside the timing window, a mistake outside it.</summary>
    private void HandleClick()
    {
        if (!CanAcceptInput || phase != Phase.Timing)
            return;

        if (RemainingTime <= 0f)
        {
            BeginResult(false);
            return;
        }

        float timingError = Mathf.Abs(BeatElapsed - beatDuration);

        if (timingError > timingTolerance)
        {
            RegisterMistake();
            return;
        }

        successfulHits++;
        indicator.SetHits(successfulHits, requiredHits);

        if (successfulHits >= requiredHits)
        {
            BeginResult(true);
            return;
        }

        indicator.SetState(RhythmIndicatorState.Hit);
        BeginAttemptFeedback(hitFeedbackDuration);
    }

    /// <summary>Counts a mistake and shows feedback, or fails when mistakes run out.</summary>
    private void RegisterMistake()
    {
        if (phase != Phase.Timing)
            return;

        mistakes++;
        ReportMistake();
        indicator.SetMistakes(mistakes, allowedMistakes);

        if (mistakes > allowedMistakes)
        {
            BeginResult(false);
            return;
        }

        indicator.SetState(RhythmIndicatorState.Miss);
        BeginAttemptFeedback(missFeedbackDuration);
    }

    /// <summary>Disables the button for a short feedback pause before the next beat.</summary>
    private void BeginAttemptFeedback(float duration)
    {
        phase = Phase.AttemptFeedback;
        feedbackRemaining = Mathf.Max(0f, duration);
        targetButton.interactable = false;

        if (feedbackRemaining <= 0f)
            BeginBeat();
    }

    /// <summary>Shows the result before completing the challenge.</summary>
    private void BeginResult(bool success)
    {
        if (!IsRunning || phase == Phase.ResultFeedback)
            return;

        phase = Phase.ResultFeedback;
        pendingSuccess = success;
        feedbackRemaining = Mathf.Max(0f, resultFeedbackDuration);

        targetButton.interactable = false;

        indicator.SetState(
            success
                ? RhythmIndicatorState.Complete
                : RhythmIndicatorState.Miss
        );

        if (feedbackRemaining <= 0f)
            Complete(pendingSuccess);
    }

    /// <summary>Disables input and the target button when the challenge stops.</summary>
    protected override void OnStopped()
    {
        ChallengeInput.SetEnabled(confirmAction, false);

        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(HandleClick);
            targetButton.interactable = false;
        }
    }

    /// <summary>Clears the counters and indicator for reuse.</summary>
    protected override void OnReset()
    {
        successfulHits = 0;
        mistakes = 0;
        feedbackRemaining = 0f;
        pendingSuccess = false;
        phase = Phase.Timing;

        if (indicator != null)
            indicator.ResetVisual();
    }
}