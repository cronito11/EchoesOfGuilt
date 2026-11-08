using UnityEngine;
using UnityEngine.UI;

public class PathCheckpoint : MonoBehaviour
{
    [SerializeField] private Image checkpointImage;

    [Header("Colors")]
    [SerializeField] private Color pendingColor = Color.gray;
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color completedColor = Color.green;

    public PathCheckpointState State { get; private set; }

    public bool Contains(Vector2 screenPosition, Camera eventCamera)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            checkpointImage.rectTransform,
            screenPosition,
            eventCamera
        );
    }

    public void SetState(PathCheckpointState state)
    {
        State = state;

        // The parent panel receives pointer events.
        checkpointImage.raycastTarget = false;

        ApplyVisualState(state);
    }

    protected virtual void ApplyVisualState(
        PathCheckpointState state)
    {
        checkpointImage.color = state switch
        {
            PathCheckpointState.Current => currentColor,
            PathCheckpointState.Completed => completedColor,
            _ => pendingColor
        };
    }
}