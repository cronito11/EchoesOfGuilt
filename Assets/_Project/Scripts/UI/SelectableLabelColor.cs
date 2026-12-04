/*
 * Program:        Echoes of Guilt
 * File:           SelectableLabelColor.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-04
 * Description:    Changes a button's label color while it is selected, matching the instruction tabs.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty selection
 *   2026-12-04  Yu-Hsuan Chen  Show the ">" selector while selected; skip it when finding the label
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

    // GUI: optional ">" cursor child, shown only while the button is selected.
    [SerializeField] private GameObject selector;

    private TMP_Text label;

    /// <summary>Finds the child Text (TMP) label.</summary>
    private void Awake()
    {
        label = FindLabel(transform, selector);
    }

    /// <summary>
    /// The first TMP text under root that isn't inside the selector, so the ">" cursor is never
    /// mistaken for the label (whatever the children's order).
    /// </summary>
    public static TMP_Text FindLabel(Transform root, GameObject selector)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (selector == null || !text.transform.IsChildOf(selector.transform))
                return text;
        }

        return null;
    }

    /// <summary>Matches the label and selector to the current selection when shown.</summary>
    private void OnEnable()
    {
        bool isSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        SetSelected(isSelected);
    }

    /// <summary>Resets the label and hides the selector when hidden while selected.</summary>
    private void OnDisable()
    {
        SetSelected(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelected(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetSelected(false);
    }

    /// <summary>Selected: dark label and ">" shown. Otherwise: light label and ">" hidden.</summary>
    private void SetSelected(bool isSelected)
    {
        if (label != null)
            label.color = isSelected ? selectedTextColor : normalTextColor;

        if (selector != null)
            selector.SetActive(isSelected);
    }
}
