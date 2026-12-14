/*
 * Program:        Echoes of Guilt
 * File:           SequenceButton.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-29
 * Description:    Reusable symbol button for the sequence mini-game; timing and pause are handled by the
 *                 challenge.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 */
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable symbol button. Timing and pause are owned by the challenge.</summary>
[RequireComponent(typeof(Button))]
public sealed class SequenceButton : MonoBehaviour
{
    [SerializeField] private Image symbolImage;
    [SerializeField] private Image outlineImage;
    [SerializeField] private GameObject highlight;
    [SerializeField] private Color normalColor = new Color32(232, 225, 211, 255);
    [SerializeField] private Color activeColor = new Color32(242, 212, 155, 255);
    [SerializeField] private Color mistakeColor = new Color32(182, 83, 83, 255);

    private Button button;
    private int symbolIndex;
    private Action<int> onSelected;

    public bool IsConfigured => symbolImage != null;

    /// <summary>Hooks up the button click.</summary>
    private void Awake() => Initialize();

    /// <summary>Gets the Button and listens for clicks (only once).</summary>
    private void Initialize()
    {
        if (button != null) return;
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    /// <summary>Sets the symbol sprite, index and click callback.</summary>
    public void Configure(Sprite sprite, int index, Action<int> callback)
    {
        Initialize();
        if (symbolImage != null)
        {
            symbolImage.sprite = sprite;
            symbolImage.preserveAspect = true;
        }
        symbolIndex = index;
        onSelected = callback;
        SetHighlighted(false);
        SetInteractable(false);
    }

    /// <summary>Enables or disables the button.</summary>
    public void SetInteractable(bool interactable)
    {
        Initialize();
        button.interactable = interactable;
    }

    /// <summary>Colours the button as idle, active or mistake.</summary>
    public void SetHighlighted(bool active, bool mistake = false)
    {
        Color color = active ? (mistake ? mistakeColor : activeColor) : normalColor;
        if (symbolImage != null) symbolImage.color = color;
        if (outlineImage != null) outlineImage.color = color;
        if (highlight != null) highlight.SetActive(active);
    }

    /// <summary>Removes the callback and resets the button.</summary>
    public void Clear()
    {
        onSelected = null;
        SetInteractable(false);
        SetHighlighted(false);
    }

    /// <summary>Reports this symbol to the challenge when clicked.</summary>
    private void HandleClick()
    {
        if (button.interactable) onSelected?.Invoke(symbolIndex);
    }

    /// <summary>Removes the click listener.</summary>
    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(HandleClick);
    }
}
