/*
 * Program:        Echoes of Guilt
 * File:           SequenceButton.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Clickable symbol button for the sequence mini-game.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Button showing one symbol in the sequence mini-game; reports its symbol index when clicked.</summary>
[RequireComponent(typeof(Button))]
public sealed class SequenceButton : MonoBehaviour
{
    [SerializeField] private Image symbolImage;

    private Button button;
    private int symbolIndex;
    private Action<int> onSelected;

    /// <summary>Hooks the button's click event.</summary>
    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    /// <summary>Sets the symbol, its index and the click callback.</summary>
    public void Configure(
        Sprite sprite,
        int index,
        Action<int> onSelected)
    {
        symbolImage.sprite = sprite;
        // GUI: preserveAspect keeps symbols from stretching inside square buttons.
        symbolImage.preserveAspect = true;

        symbolIndex = index;
        this.onSelected = onSelected;
    }

    /// <summary>Enables or disables clicking.</summary>
    public void SetInteractable(bool interactable)
    {
        button.interactable = interactable;
    }

    /// <summary>Removes the callback and disables the button.</summary>
    public void Clear()
    {
        onSelected = null;
        SetInteractable(false);
    }

    /// <summary>Reports this button's symbol index.</summary>
    private void HandleClick()
    {
        onSelected?.Invoke(symbolIndex);
    }

    /// <summary>Unhooks the click event.</summary>
    private void OnDestroy()
    {
        button.onClick.RemoveListener(HandleClick);
    }
}