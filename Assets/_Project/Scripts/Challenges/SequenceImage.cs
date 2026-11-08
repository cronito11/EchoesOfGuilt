using UnityEngine;
using UnityEngine.UI;

public class SequenceImage : MonoBehaviour
{
    [SerializeField] private Image symbolImage;

    [Header("Colors")]
    [SerializeField] private Color pendingColor = Color.white;
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color completedColor = Color.green;

    public SequenceImageState State { get; private set; }

    public void Configure(Sprite sprite)
    {
        symbolImage.sprite = sprite;
        symbolImage.preserveAspect = true;
        symbolImage.raycastTarget = false;

        SetState(SequenceImageState.Pending);
    }

    public void SetState(SequenceImageState state)
    {
        State = state;
        ApplyVisualState(state);
    }

    protected virtual void ApplyVisualState(SequenceImageState state)
    {
        symbolImage.color = state switch
        {
            SequenceImageState.Current => currentColor,
            SequenceImageState.Completed => completedColor,
            _ => pendingColor
        };
    }
}