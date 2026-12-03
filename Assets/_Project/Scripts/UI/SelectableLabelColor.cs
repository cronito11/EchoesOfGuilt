/*
 * Program:        Echoes of Guilt
 * File:           SelectableLabelColor.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-02
 * Description:    Changes a button's label color while it is selected, matching the instruction tabs.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty selection
 */
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Label turns dark while the button is selected (its Sprite Swap shows the light selected sprite) and back to
/// white when deselected, the same look as the instruction tabs.
/// </summary>
public sealed class SelectableLabelColor : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Color selectedTextColor = Color.black;
    [SerializeField] private Color normalTextColor = Color.white;

    private TMP_Text label;

    /// <summary>Finds the child Text (TMP) label.</summary>
    private void Awake()
    {
        label = GetComponentInChildren<TMP_Text>(true);
    }

    /// <summary>Matches the label to the current selection when shown.</summary>
    private void OnEnable()
    {
        bool isSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        SetColor(isSelected);
    }

    /// <summary>Resets the label when hidden while selected.</summary>
    private void OnDisable()
    {
        SetColor(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetColor(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetColor(false);
    }

    private void SetColor(bool isSelected)
    {
        if (label != null)
            label.color = isSelected ? selectedTextColor : normalTextColor;
    }
}
