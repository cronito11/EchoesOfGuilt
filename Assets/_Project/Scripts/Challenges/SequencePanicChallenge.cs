using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SequencePanicChallenge : PanicChallenge
{
    [Header("Symbols")]
    [SerializeField] private List<Sprite> symbolOptions = new();

    [Header("Buttons")]
    [SerializeField] private SequenceButton buttonPrefab;
    [SerializeField] private Transform buttonsRoot;

    [Header("Sequence")]
    [SerializeField] private SequenceImage sequenceImagePrefab;

    [SerializeField] private Transform sequenceRoot;
    [SerializeField, Min(1)] private int sequenceLength = 5;

    [Header("Optional Text")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text progressText;

    [Header("Sequence Colors")]
    [SerializeField] private Color pendingColor = Color.white;
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color completedColor = Color.green;

    private readonly List<int> sequence = new();
    private readonly List<SequenceButton> buttons = new();
    private readonly List<SequenceImage> sequenceImages = new();

    private int completedSteps;

    protected override void OnBegin()
    {
        if (!ValidateSetup())
        {
            Complete(false);
            return;
        }

        completedSteps = 0;
        sequence.Clear();

        CreateButtons();
        GenerateSequence();
        RefreshDisplay();

        if (instructionText != null)
            instructionText.text = "Select the symbols in order";
    }

    private bool ValidateSetup()
    {
        if (buttonPrefab == null ||
            buttonsRoot == null ||
            sequenceImagePrefab == null ||
            sequenceRoot == null ||
            sequenceLength < 1 ||
            symbolOptions.Count < 2)
        {
            Debug.LogError(
                "Sequence challenge: assign both prefabs, both roots, " +
                "and at least two symbol sprites.",
                this
            );

            return false;
        }

        foreach (var sprite in symbolOptions)
        {
            if (sprite == null)
            {
                Debug.LogError(
                    "Sequence challenge: a symbol sprite is missing.",
                    this
                );

                return false;
            }
        }

        return true;
    }

    private void CreateButtons()
    {
        // Reuse existing buttons when the challenge is pooled.
        while (buttons.Count < symbolOptions.Count)
        {
            SequenceButton button = Instantiate(
                buttonPrefab,
                buttonsRoot,
                false
            );

            buttons.Add(button);
        }

        for (int i = 0; i < buttons.Count; i++)
        {
            SequenceButton button = buttons[i];
            bool isUsed = i < symbolOptions.Count;

            button.gameObject.SetActive(isUsed);

            if (!isUsed)
            {
                button.Clear();
                continue;
            }

            button.Configure(symbolOptions[i], i, SubmitStep);
            button.SetInteractable(true);
        }
    }

    private void GenerateSequence()
    {
        while (sequenceImages.Count < sequenceLength)
        {
            SequenceImage image = Instantiate(
                sequenceImagePrefab,
                sequenceRoot,
                false
            );

            sequenceImages.Add(image);
        }

        for (int i = 0; i < sequenceImages.Count; i++)
        {
            bool isUsed = i < sequenceLength;
            sequenceImages[i].gameObject.SetActive(isUsed);

            if (!isUsed)
                continue;

            int symbolIndex = Random.Range(0, symbolOptions.Count);

            sequence.Add(symbolIndex);
            sequenceImages[i].Configure(symbolOptions[symbolIndex]);
        }
    }

    public void SubmitStep(int symbolIndex)
    {
        if (!CanAcceptInput)
            return;

        if (symbolIndex != sequence[completedSteps])
        {
            Complete(false);
            return;
        }

        completedSteps++;
        RefreshDisplay();

        if (completedSteps >= sequence.Count)
            Complete(true);
    }

    private void RefreshDisplay()
    {
        for (int i = 0; i < sequence.Count; i++)
        {
            SequenceImageState state = i < completedSteps
                ? SequenceImageState.Completed
                : i == completedSteps
                    ? SequenceImageState.Current
                    : SequenceImageState.Pending;

            sequenceImages[i].SetState(state);
        }

        if (progressText != null)
            progressText.text = $"{completedSteps} / {sequence.Count}";
    }

    protected override void OnStopped()
    {
        foreach (var button in buttons)
            button.Clear();
    }

    protected override void OnReset()
    {
        sequence.Clear();
        completedSteps = 0;

        foreach (var image in sequenceImages)
            image.gameObject.SetActive(false);
    }
}
