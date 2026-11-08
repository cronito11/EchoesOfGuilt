using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RhythmIndicator : MonoBehaviour
{
    [SerializeField] private RectTransform shrinkingRing;
    [SerializeField] private Image shrinkingRingImage;
    [SerializeField] private Image targetImage;
    [SerializeField] private TMP_Text statusText;

    [Header("Appearance")]
    [SerializeField, Min(1.1f)] private float startingScale = 2.5f;
    [SerializeField] private Color waitingColor = Color.white;
    [SerializeField] private Color readyColor = Color.green;
    [SerializeField] private Color missColor = Color.red;

    public RhythmIndicatorState State { get; private set; }

    public void ResetVisual()
    {
        SetProgress(0f);
        SetState(RhythmIndicatorState.Waiting);
    }

    // 0 = initial size, 1 = aligned with the fixed target.
    public void SetProgress(float progress)
    {
        float scale = Mathf.Max(
            0f,
            Mathf.LerpUnclamped(startingScale, 1f, progress)
        );

        shrinkingRing.localScale = Vector3.one * scale;
    }

    public void SetState(RhythmIndicatorState state)
    {
        State = state;
        ApplyVisualState(state);
    }

    protected virtual void ApplyVisualState(
        RhythmIndicatorState state)
    {
        Color color;
        string message;

        switch (state)
        {
            case RhythmIndicatorState.Ready:
                color = readyColor;
                message = "CLICK!";
                break;

            case RhythmIndicatorState.Hit:
                color = readyColor;
                message = "HIT";
                break;

            case RhythmIndicatorState.Miss:
                color = missColor;
                message = "MISSED";
                break;

            case RhythmIndicatorState.Complete:
                color = readyColor;
                message = "COMPLETE";
                break;

            default:
                color = waitingColor;
                message = "WAIT";
                break;
        }

        targetImage.color = color;
        shrinkingRingImage.color = color;
        statusText.text = message;
        statusText.color = color;
    }
}