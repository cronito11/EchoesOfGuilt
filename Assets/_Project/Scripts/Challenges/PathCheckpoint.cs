/*
 * Program:        Echoes of Guilt
 * File:           PathCheckpoint.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    One point of the "follow the path" panic mini-game; colours itself by state.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using UnityEngine;
using UnityEngine.UI;

/// <summary>UI point in the path mini-game, coloured by its state.</summary>
public class PathCheckpoint : MonoBehaviour
{
    [SerializeField] private Image checkpointImage;

    // GUI: colour coding - grey = not reached yet, yellow = the next point to touch, green = already passed.
    [Header("Colors")]
    [SerializeField] private Color pendingColor = Color.gray;
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color completedColor = Color.green;

    public PathCheckpointState State { get; private set; }

    /// <summary>Checks whether a screen position is over this checkpoint.</summary>
    public bool Contains(Vector2 screenPosition, Camera eventCamera)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            checkpointImage.rectTransform,
            screenPosition,
            eventCamera
        );
    }

    /// <summary>Sets the state and updates the colour.</summary>
    public void SetState(PathCheckpointState state)
    {
        State = state;

        // The parent panel receives pointer events.
        checkpointImage.raycastTarget = false;

        ApplyVisualState(state);
    }

    /// <summary>Applies the colour for a state; can be overridden for other visuals.</summary>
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