using System;
using UnityEngine;
using UnityEngine.UI;

public class RhythmPanicChallenge : PanicChallenge
{
    private enum Phase
    {
        Timing,
        AttemptFeedback,
        ResultFeedback
    }

    [Header("References")]
    [SerializeField] private RhythmIndicator indicator;
    [SerializeField] private Button targetButton;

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

        BeginBeat();
    }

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

        UpdateBeat();
    }

    protected override void OnTimeout()
    {
        if (phase == Phase.ResultFeedback)
            return;

        indicator.SetTime(0f, Duration);
        BeginResult(false);
    }

    private void BeginBeat()
    {
        phase = Phase.Timing;
        beatStartedAt = RemainingTime;

        indicator.SetProgress(0f);
        indicator.SetState(RhythmIndicatorState.Waiting);

        targetButton.interactable = true;
        targetButton.Select();
    }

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

    private void RegisterMistake()
    {
        if (phase != Phase.Timing)
            return;

        mistakes++;
        indicator.SetMistakes(mistakes, allowedMistakes);

        if (mistakes > allowedMistakes)
        {
            BeginResult(false);
            return;
        }

        indicator.SetState(RhythmIndicatorState.Miss);
        BeginAttemptFeedback(missFeedbackDuration);
    }

    private void BeginAttemptFeedback(float duration)
    {
        phase = Phase.AttemptFeedback;
        feedbackRemaining = Mathf.Max(0f, duration);
        targetButton.interactable = false;

        if (feedbackRemaining <= 0f)
            BeginBeat();
    }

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

    protected override void OnStopped()
    {
        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(HandleClick);
            targetButton.interactable = false;
        }
    }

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