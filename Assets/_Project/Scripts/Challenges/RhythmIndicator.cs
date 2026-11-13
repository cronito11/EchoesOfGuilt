/*
 * Program:        Echoes of Guilt
 * File:           RhythmIndicator.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Visual for the rhythm mini-game: a ring shrinks onto a target and colours show timing.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rhythm mini-game visual: a ring shrinks onto a target to show when to click.</summary>
public class RhythmIndicator : MonoBehaviour
{
    // GUI: the shrinking ring is scaled down onto the fixed target image; when they line up, the player should click.
    [SerializeField] private RectTransform shrinkingRing;
    [SerializeField] private Image shrinkingRingImage;
    [SerializeField] private Image targetImage;
    [SerializeField] private TMP_Text statusText;

    // GUI: white = wait, green = click now / hit, red = missed.
    [Header("Appearance")]
    [SerializeField, Min(1.1f)] private float startingScale = 2.5f;
    [SerializeField] private Color waitingColor = Color.white;
    [SerializeField] private Color readyColor = Color.green;
    [SerializeField] private Color missColor = Color.red;

    public RhythmIndicatorState State { get; private set; }

    /// <summary>Puts the ring back to its start size and shows WAIT.</summary>
    public void ResetVisual()
    {
        SetProgress(0f);
        SetState(RhythmIndicatorState.Waiting);
    }

    // 0 = initial size, 1 = aligned with the fixed target.
    /// <summary>Scales the ring between its start size and the target size.</summary>
    public void SetProgress(float progress)
    {
        float scale = Mathf.Max(
            0f,
            Mathf.LerpUnclamped(startingScale, 1f, progress)
        );

        shrinkingRing.localScale = Vector3.one * scale;
    }

    /// <summary>Sets the state and updates colours and text.</summary>
    public void SetState(RhythmIndicatorState state)
    {
        State = state;
        ApplyVisualState(state);
    }

    /// <summary>Applies the colour and message for a state to the ring, target and text.</summary>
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