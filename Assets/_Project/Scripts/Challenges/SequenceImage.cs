/*
 * Program:        Echoes of Guilt
 * File:           SequenceImage.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    One symbol in the sequence the player must repeat; coloured by progress.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows one symbol of the target sequence, coloured by progress.</summary>
public class SequenceImage : MonoBehaviour
{
    [SerializeField] private Image symbolImage;

    // GUI: white = still to do, yellow = next symbol to press, green = done.
    [Header("Colors")]
    [SerializeField] private Color pendingColor = Color.white;
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color completedColor = Color.green;

    public SequenceImageState State { get; private set; }

    /// <summary>Sets the symbol and resets to Pending.</summary>
    public void Configure(Sprite sprite)
    {
        symbolImage.sprite = sprite;
        symbolImage.preserveAspect = true;
        // Display only; clicks go to the buttons below.
        symbolImage.raycastTarget = false;

        SetState(SequenceImageState.Pending);
    }

    /// <summary>Sets the state and updates the colour.</summary>
    public void SetState(SequenceImageState state)
    {
        State = state;
        ApplyVisualState(state);
    }

    /// <summary>Applies the colour for a state.</summary>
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