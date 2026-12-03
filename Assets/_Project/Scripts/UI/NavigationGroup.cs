/*
 * Program:        Echoes of Guilt
 * File:           NavigationGroup.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-02
 * Description:    Explicit keyboard / gamepad navigation for a row or column of buttons.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add explicit navigation for menu buttons
 */
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Replaces Automatic navigation on a list of Selectables, which guesses by distance and can skip buttons or jump
/// to something outside the list. Moves only to the previous / next item; past the ends focus stays.
/// </summary>
public sealed class NavigationGroup : MonoBehaviour
{
    // GUI: the buttons in on-screen order (top to bottom, or left to right).
    [SerializeField] private Selectable[] items;

    // Off: a column (Up / Down move through the list). On: a row (Left / Right move through the list).
    [SerializeField] private bool horizontal;

    // Where the other direction goes from any item (column: Left / Right, row: Up / Down). Empty = stay.
    [Header("Leave the group (optional)")]
    [SerializeField] private Selectable crossBefore;  // column: Left, row: Up
    [SerializeField] private Selectable crossAfter;   // column: Right, row: Down

    /// <summary>Sets every item's navigation.</summary>
    private void Awake()
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] == null)
                continue;

            Selectable previous = i > 0 ? items[i - 1] : null;
            Selectable next = i < items.Length - 1 ? items[i + 1] : null;

            Navigation navigation = new Navigation { mode = Navigation.Mode.Explicit };

            if (horizontal)
            {
                navigation.selectOnLeft = previous;
                navigation.selectOnRight = next;
                navigation.selectOnUp = crossBefore;
                navigation.selectOnDown = crossAfter;
            }
            else
            {
                navigation.selectOnUp = previous;
                navigation.selectOnDown = next;
                navigation.selectOnLeft = crossBefore;
                navigation.selectOnRight = crossAfter;
            }

            items[i].navigation = navigation;
        }
    }
}
