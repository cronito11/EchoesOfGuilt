/* Echoes of Guilt - SequencePanicChallenge
 * Watch a pattern, repeat it, and complete the configured rounds.
 * Uses the existing PanicChallenge and ResultMarker components.
 */
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class SequencePanicChallenge : PanicChallenge
{
    private enum Phase
    {
        WatchDelay, WatchSymbol, WatchGap, Input,
        StepFeedback, MistakeFeedback, RoundFeedback, ResultFeedback
    }

    [Header("Presentation")]
    [SerializeField] private SequenceIndicator indicator;
    [SerializeField] private SequenceButton buttonPrefab;
    [SerializeField] private Transform buttonsRoot;
    [SerializeField] private List<Sprite> symbolOptions = new();

    [Header("Rules")]
    [SerializeField, Min(1)] private int sequenceLength = 4;
    [SerializeField, Min(1)] private int requiredRounds = 3;
    [Tooltip("Tolerated mistakes across the entire challenge. 3 means the FOURTH fails.")]
    [SerializeField, Min(0)] private int allowedMistakes = 3;

    [Header("Playback - real seconds")]
    [SerializeField, Min(0f)] private float watchDelay = 0.5f;
    [SerializeField, Min(0.05f)] private float symbolDuration = 0.45f;
    [Tooltip("Dark gap also makes consecutive identical symbols distinguishable.")]
    [SerializeField, Min(0.05f)] private float symbolGap = 0.2f;

    [Header("Feedback - real seconds")]
    [SerializeField, Min(0f)] private float stepFeedbackDuration = 0.15f;
    [SerializeField, Min(0f)] private float mistakeFeedbackDuration = 0.6f;
    [SerializeField, Min(0f)] private float roundFeedbackDuration = 0.6f;
    [Tooltip("Delay before OnCompleted, so the final animation can play before pooling.")]
    [SerializeField, Min(0f)] private float resultFeedbackDuration = 0.8f;

    private readonly List<int> sequence = new();
    private readonly List<SequenceButton> buttons = new();
    private Phase phase;
    private float phaseRemaining;
    private int playbackIndex;
    private int completedSteps;
    private int completedRounds;
    private int mistakes;
    private bool pendingSuccess;

    /// <summary>Optional difficulty configuration before Begin. Inspector values work without this.</summary>
    public void ConfigureRules(int length, int rounds, int toleratedMistakes)
    {
        if (IsRunning) throw new InvalidOperationException("Cannot change rules during a challenge.");
        if (length < 1) throw new ArgumentOutOfRangeException(nameof(length));
        if (rounds < 1) throw new ArgumentOutOfRangeException(nameof(rounds));
        if (toleratedMistakes < 0) throw new ArgumentOutOfRangeException(nameof(toleratedMistakes));
        sequenceLength = length;
        requiredRounds = rounds;
        allowedMistakes = toleratedMistakes;
    }

    protected override void OnBegin()
    {
        ClampSettings();
        if (!ValidateSetup())
        {
            Complete(false);
            return;
        }

        completedSteps = completedRounds = mistakes = 0;
        pendingSuccess = false;
        CreateButtons();
        indicator.Prepare(sequenceLength, requiredRounds, allowedMistakes, Duration);
        GeneratePattern();
        BeginWatch();
    }

    public override void UnscaledTick(float deltaTime)
    {
        if (!IsRunning || !isActiveAndEnabled) return;
        bool paused = TimeManager == null || TimeManager.IsPaused;
        if (indicator != null) indicator.SetFeedbackPaused(paused);
        SetButtonsInteractable(!paused && phase == Phase.Input);
        if (!CanAcceptInput) return;
        deltaTime = Mathf.Max(0f, deltaTime);

        // The outcome is already decided; allow its animation to finish without a timeout override.
        if (phase == Phase.ResultFeedback)
        {
            phaseRemaining -= deltaTime;
            if (phaseRemaining <= 0f) Complete(pendingSuccess);
            return;
        }

        base.UnscaledTick(deltaTime);
        // Timeout or an event listener may have completed/released this pooled instance.
        if (!IsRunning) return;
        indicator.SetTime(RemainingTime, Duration);
        if (phase == Phase.ResultFeedback || !CanAcceptInput) return;

        // All playback, retries, and between-round feedback consume the SAME countdown.
        if (phase == Phase.Input) return;
        phaseRemaining -= deltaTime;
        // Carry time across playback boundaries instead of accumulating frame drift.
        while (phaseRemaining <= 0f && IsRunning &&
               phase != Phase.Input && phase != Phase.ResultFeedback)
        {
            float leftover = -phaseRemaining;
            AdvancePhase();
            if (phase != Phase.Input && phase != Phase.ResultFeedback)
                phaseRemaining -= leftover;
        }
    }

    public void SubmitStep(int symbolIndex)
    {
        if (!CanAcceptInput || phase != Phase.Input) return;
        if (RemainingTime <= 0f)
        {
            BeginResult(false);
            return;
        }
        if (symbolIndex < 0 || symbolIndex >= symbolOptions.Count) return;

        SetButtonsInteractable(false);
        ClearHighlights();
        bool correct = symbolIndex == sequence[completedSteps];
        buttons[symbolIndex].SetHighlighted(true, !correct);

        if (!correct)
        {
            mistakes++;
            indicator.SetMistakes(mistakes, allowedMistakes);
            if (mistakes > allowedMistakes)
            {
                BeginResult(false);
                return;
            }
            indicator.ShowMistake();
            Enter(Phase.MistakeFeedback, mistakeFeedbackDuration);
            return;
        }

        completedSteps++;
        indicator.SetSteps(completedSteps, sequence.Count);
        if (completedSteps == sequence.Count)
        {
            completedRounds++;
            indicator.SetRounds(completedRounds, requiredRounds);
            if (completedRounds == requiredRounds)
            {
                BeginResult(true);
                return;
            }
            indicator.ShowRoundComplete();
            Enter(Phase.RoundFeedback, roundFeedbackDuration);
        }
        else
        {
            indicator.ShowHit();
            Enter(Phase.StepFeedback, stepFeedbackDuration);
        }
    }

    private void AdvancePhase()
    {
        switch (phase)
        {
            case Phase.WatchDelay:
                ShowPlaybackSymbol();
                break;
            case Phase.WatchSymbol:
                ClearHighlights();
                Enter(Phase.WatchGap, symbolGap);
                break;
            case Phase.WatchGap:
                playbackIndex++;
                if (playbackIndex < sequence.Count) ShowPlaybackSymbol();
                else BeginInput(true);
                break;
            case Phase.StepFeedback:
                BeginInput(false);
                break;
            case Phase.MistakeFeedback:
                BeginWatch(); // Keep the same pattern; only reset input progress.
                break;
            case Phase.RoundFeedback:
                GeneratePattern();
                BeginWatch();
                break;
        }
    }

    private void BeginWatch()
    {
        completedSteps = playbackIndex = 0;
        SetButtonsInteractable(false);
        ClearHighlights();
        indicator.SetSteps(0, sequence.Count);
        indicator.ShowWatch();
        Enter(Phase.WatchDelay, watchDelay);
    }

    private void ShowPlaybackSymbol()
    {
        buttons[sequence[playbackIndex]].SetHighlighted(true);
        Enter(Phase.WatchSymbol, symbolDuration);
    }

    private void BeginInput(bool announce)
    {
        ClearHighlights();
        Enter(Phase.Input, 0f);
        SetButtonsInteractable(true);
        if (announce) indicator.ShowInput();
    }

    private void BeginResult(bool success)
    {
        if (!IsRunning || phase == Phase.ResultFeedback) return;
        pendingSuccess = success;
        Enter(Phase.ResultFeedback, resultFeedbackDuration);
        SetButtonsInteractable(false);
        indicator.SetTime(RemainingTime, Duration);
        indicator.ShowResult(success);
        if (resultFeedbackDuration <= 0f) Complete(success);
    }

    protected override void OnTimeout() => BeginResult(false);

    private void Enter(Phase next, float duration)
    {
        phase = next;
        phaseRemaining = duration;
    }

    private void GeneratePattern()
    {
        // Ensure the next round differs from the previous one, without an unbounded retry loop.
        int previousFirst = sequence.Count > 0 ? sequence[0] : -1;
        bool identical = sequence.Count == sequenceLength;
        for (int i = 0; i < sequenceLength; i++)
        {
            int value = UnityEngine.Random.Range(0, symbolOptions.Count);
            if (i < sequence.Count)
            {
                identical &= sequence[i] == value;
                sequence[i] = value;
            }
            else sequence.Add(value);
        }
        if (identical)
            sequence[0] = (previousFirst + UnityEngine.Random.Range(1, symbolOptions.Count)) % symbolOptions.Count;
    }

    private void CreateButtons()
    {
        while (buttons.Count < symbolOptions.Count)
            buttons.Add(Instantiate(buttonPrefab, buttonsRoot, false));

        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].Clear();
            buttons[i].gameObject.SetActive(i < symbolOptions.Count);
            if (i < symbolOptions.Count) buttons[i].Configure(symbolOptions[i], i, SubmitStep);
        }
        sequence.Clear();
    }

    private void SetButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < buttons.Count; i++)
            buttons[i].SetInteractable(interactable && i < symbolOptions.Count);
    }

    private void ClearHighlights()
    {
        foreach (SequenceButton button in buttons) button.SetHighlighted(false);
    }

    protected override void OnStopped()
    {
        foreach (SequenceButton button in buttons) button.Clear();
        if (indicator != null) indicator.SetFeedbackPaused(true);
    }

    protected override void OnReset()
    {
        sequence.Clear();
        completedSteps = completedRounds = mistakes = playbackIndex = 0;
        phaseRemaining = 0f;
        pendingSuccess = false;
        phase = Phase.WatchDelay;
        foreach (SequenceButton button in buttons) button.gameObject.SetActive(false);
        if (indicator != null) indicator.ResetVisual();
    }

    private bool ValidateSetup()
    {
        if (indicator == null || buttonPrefab == null || !buttonPrefab.IsConfigured ||
            buttonsRoot == null || symbolOptions == null || symbolOptions.Count < 2 ||
            symbolOptions.Exists(sprite => sprite == null))
        {
            Debug.LogError("Sequence: assign indicator, button prefab with symbol Image, buttons root, and at least two symbol sprites.", this);
            return false;
        }
        return indicator.ValidateSetup(sequenceLength, requiredRounds, allowedMistakes);
    }

    private void OnValidate() => ClampSettings();

    private void ClampSettings()
    {
        sequenceLength = Mathf.Max(1, sequenceLength);
        requiredRounds = Mathf.Max(1, requiredRounds);
        allowedMistakes = Mathf.Max(0, allowedMistakes);
        watchDelay = Mathf.Max(0f, watchDelay);
        symbolDuration = Mathf.Max(0.05f, symbolDuration);
        symbolGap = Mathf.Max(0.05f, symbolGap);
        stepFeedbackDuration = Mathf.Max(0f, stepFeedbackDuration);
        mistakeFeedbackDuration = Mathf.Max(0f, mistakeFeedbackDuration);
        roundFeedbackDuration = Mathf.Max(0f, roundFeedbackDuration);
        resultFeedbackDuration = Mathf.Max(0f, resultFeedbackDuration);
    }
}
