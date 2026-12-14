/*
 * Program:        Echoes of Guilt
 * File:           SequencePanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-05
 * Description:    Sequence panic mini-game: watch a symbol pattern, then repeat it with clicks or directional
 *                 input for the configured rounds.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-04  Siying Li                   Report mistakes for the wrong-input sound
 *   2026-12-04  Yu-Hsuan Chen               Modify sequence and path challenge and fix level3 next btn in EndMenu
 *   2026-12-05  Siying Li                   Add UI SFX and changed player charged attack sfx
 */
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Sequence mini-game: watch a symbol pattern, then repeat it with clicks or directions.</summary>
public sealed class SequencePanicChallenge : PanicChallenge
{
    /// <summary>Stage of the playback and input cycle.</summary>
    private enum Phase
    {
        WatchDelay, WatchSymbol, WatchGap, Input,
        StepFeedback, MistakeFeedback, RoundFeedback, ResultFeedback
    }

    // GUI: symbol buttons are created under buttonsRoot, in a cross layout with a D-pad in the middle.
    [Header("Presentation")]
    [SerializeField] private SequenceIndicator indicator;
    [SerializeField] private SequenceButton buttonPrefab;
    [SerializeField] private Transform buttonsRoot;
    [SerializeField] private List<Sprite> symbolOptions = new();

    [Header("Keyboard / Gamepad")]
    [Tooltip("Challenge/Direction: WASD, arrow keys, D-pad or left stick.")]
    [SerializeField] private InputActionReference directionAction;
    [Tooltip("Direction that picks each symbol, by index. Snapped to the nearest of up/right/down/left.")]
    [SerializeField] private Vector2[] symbolDirections = { Vector2.up, Vector2.right, Vector2.left, Vector2.down };
    [SerializeField, Range(0.2f, 1f)] private float directionPressThreshold = 0.6f;
    [SerializeField, Range(0f, 0.9f)] private float directionReleaseThreshold = 0.3f;
    [Tooltip("Arrange the buttons as a cross matching their directions (turns off the GridLayoutGroup).")]
    [SerializeField] private bool crossLayout = true;
    [Tooltip("Distance from the cross centre to each button centre, in Canvas units.")]
    [SerializeField, Min(0f)] private float crossOffset = 105f;
    [SerializeField, Min(10f)] private float crossButtonSize = 95f;
    [Tooltip("Optional D-pad drawn behind the buttons (sized 3 x Cross Offset so each arm sits under a button). Created automatically when empty.")]
    [SerializeField] private DirectionPadIcon centerPad;
    [SerializeField] private Color padIdleColor = new Color(1f, 1f, 1f, 0.12f);
    [Tooltip("Arm colour while its direction is pressed.")]
    [SerializeField] private Color padActiveColor = new Color(1f, 1f, 1f, 0.45f);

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
    // A direction must return to neutral before the next one counts, so held keys don't repeat.
    private bool directionArmed;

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

    /// <summary>Validates setup, creates the buttons, enables direction input and plays the first pattern.</summary>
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
        directionArmed = false;
        ChallengeInput.WarnIfMissing(this, directionAction);
        ChallengeInput.SetEnabled(directionAction, true);
        indicator.Prepare(sequenceLength, requiredRounds, allowedMistakes, Duration);
        GeneratePattern();
        BeginWatch();
    }

    /// <summary>Runs the countdown, playback timing and direction input each frame.</summary>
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
        if (phase == Phase.Input)
        {
            ReadDirectionInput();
            return;
        }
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

    /// <summary>Checks one chosen symbol against the pattern and advances, retries or ends the challenge.</summary>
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
            ReportMistake();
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

    /// <summary>Turns a direction press into a symbol choice; input must return to neutral between presses.</summary>
    private void ReadDirectionInput()
    {
        Vector2 input = ChallengeInput.ReadVector(directionAction);
        float magnitude = input.magnitude;
        if (magnitude <= directionReleaseThreshold)
        {
            directionArmed = true;
            return;
        }
        if (!directionArmed || magnitude < directionPressThreshold) return;

        directionArmed = false;
        Vector2 direction = Snap(input);
        if (centerPad != null) centerPad.Flash(direction);
        int index = FindSymbolForDirection(direction);
        if (index >= 0) SubmitStep(index);
    }

    /// <summary>Index of the symbol mapped to a direction, or -1 if none.</summary>
    private int FindSymbolForDirection(Vector2 direction)
    {
        int count = Mathf.Min(symbolOptions.Count, symbolDirections.Length);
        for (int i = 0; i < count; i++)
            if (Snap(symbolDirections[i]) == direction) return i;
        return -1;
    }

    /// <summary>Nearest cardinal direction; zero for zero input.</summary>
    private static Vector2 Snap(Vector2 v)
    {
        if (v == Vector2.zero) return Vector2.zero;
        return Mathf.Abs(v.x) > Mathf.Abs(v.y)
            ? new Vector2(Mathf.Sign(v.x), 0f)
            : new Vector2(0f, Mathf.Sign(v.y));
    }

    /// <summary>Moves to the next playback or feedback phase when the current one ends.</summary>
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

    /// <summary>Resets input progress and starts playing the pattern.</summary>
    private void BeginWatch()
    {
        completedSteps = playbackIndex = 0;
        SetButtonsInteractable(false);
        ClearHighlights();
        indicator.SetSteps(0, sequence.Count);
        indicator.ShowWatch();
        Enter(Phase.WatchDelay, watchDelay);
    }

    /// <summary>Highlights the current symbol of the pattern.</summary>
    private void ShowPlaybackSymbol()
    {
        buttons[sequence[playbackIndex]].SetHighlighted(true);
        Enter(Phase.WatchSymbol, symbolDuration);
    }

    /// <summary>Lets the player start repeating the pattern.</summary>
    private void BeginInput(bool announce)
    {
        ClearHighlights();
        // A direction still held from before input started must be released first.
        directionArmed = false;
        Enter(Phase.Input, 0f);
        SetButtonsInteractable(true);
        if (announce) indicator.ShowInput();
    }

    /// <summary>Shows the result before completing the challenge.</summary>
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

    /// <summary>Fails the challenge when time runs out.</summary>
    protected override void OnTimeout() => BeginResult(false);

    /// <summary>Switches phase and sets how long it lasts.</summary>
    private void Enter(Phase next, float duration)
    {
        phase = next;
        phaseRemaining = duration;
    }

    /// <summary>Creates a new random pattern that differs from the previous one.</summary>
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

    /// <summary>Creates or reuses one button per symbol and applies the layout.</summary>
    private void CreateButtons()
    {
        while (buttons.Count < symbolOptions.Count)
            buttons.Add(Instantiate(buttonPrefab, buttonsRoot, false));

        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].Clear();
            buttons[i].gameObject.SetActive(i < symbolOptions.Count);
            if (i < symbolOptions.Count)
                buttons[i].Configure(symbolOptions[i], i, SubmitStep);
        }
        ApplyCrossLayout();
        sequence.Clear();
    }

    /// <summary>Places each button on the side its direction points to, over a large D-pad backdrop.</summary>
    private void ApplyCrossLayout()
    {
        var grid = buttonsRoot.GetComponent<UnityEngine.UI.GridLayoutGroup>();
        if (grid != null) grid.enabled = !crossLayout;
        if (centerPad != null) centerPad.SetVisible(crossLayout);
        if (!crossLayout) return;

        int count = Mathf.Min(symbolOptions.Count, buttons.Count);
        for (int i = 0; i < count; i++)
        {
            if (buttons[i].transform is not RectTransform rect) continue;
            Vector2 direction = i < symbolDirections.Length ? Snap(symbolDirections[i]) : Vector2.zero;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(crossButtonSize, crossButtonSize);
            rect.anchoredPosition = direction * crossOffset;
        }

        // The pad's rect is split into thirds, so 3 x crossOffset centres each arm under its button.
        float padSize = 3f * crossOffset;
        if (centerPad == null)
            centerPad = DirectionPadIcon.Create(buttonsRoot, "CenterPad", padSize);
        if (centerPad.transform is RectTransform padRect)
        {
            padRect.anchorMin = padRect.anchorMax = padRect.pivot = new Vector2(0.5f, 0.5f);
            padRect.anchoredPosition = Vector2.zero;
            padRect.sizeDelta = new Vector2(padSize, padSize);
        }
        centerPad.SetColors(padIdleColor, padActiveColor);
        centerPad.SetVisible(true);
        centerPad.transform.SetAsFirstSibling(); // behind the buttons
    }

    /// <summary>Enables or disables the symbol buttons.</summary>
    private void SetButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < buttons.Count; i++)
            buttons[i].SetInteractable(interactable && i < symbolOptions.Count);
    }

    /// <summary>Removes every button highlight.</summary>
    private void ClearHighlights()
    {
        foreach (SequenceButton button in buttons) button.SetHighlighted(false);
    }

    /// <summary>Disables input and clears the buttons when the challenge stops.</summary>
    protected override void OnStopped()
    {
        ChallengeInput.SetEnabled(directionAction, false);
        foreach (SequenceButton button in buttons) button.Clear();
        if (indicator != null) indicator.SetFeedbackPaused(true);
    }

    /// <summary>Clears the pattern, counters and indicator for reuse.</summary>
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

    /// <summary>Checks the references, sprites and indicator markers.</summary>
    private bool ValidateSetup()
    {
        if (indicator == null || buttonPrefab == null || !buttonPrefab.IsConfigured ||
            buttonsRoot == null || symbolOptions == null || symbolOptions.Count < 2 ||
            symbolOptions.Exists(sprite => sprite == null))
        {
            Debug.LogError("Sequence: assign indicator, button prefab with symbol Image, buttons root, and at least two symbol sprites.", this);
            return false;
        }
        ValidateDirections();
        return indicator.ValidateSetup(sequenceLength, requiredRounds, allowedMistakes);
    }

    /// <summary>Keyboard/gamepad needs one distinct direction per symbol; mouse play works regardless.</summary>
    private void ValidateDirections()
    {
        int count = symbolOptions.Count;
        bool valid = symbolDirections != null && symbolDirections.Length >= count && count <= 4;
        for (int i = 0; valid && i < count; i++)
            for (int j = 0; j < i; j++)
                if (Snap(symbolDirections[i]) == Vector2.zero || Snap(symbolDirections[i]) == Snap(symbolDirections[j]))
                    valid = false;
        if (!valid)
            Debug.LogWarning("Sequence: give each symbol a distinct up/right/down/left direction (max 4 symbols) " +
                             "for keyboard/gamepad play.", this);
    }

    /// <summary>Keeps Inspector values in range.</summary>
    private void OnValidate() => ClampSettings();

    /// <summary>Clamps the rules and durations to valid values.</summary>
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
