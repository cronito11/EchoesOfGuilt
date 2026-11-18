/*
 * Program:        Echoes of Guilt
 * File:           SpeedModifierStack.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Keeps the speed multipliers applied by each source and combines them into one value.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add movement modifiers for Level2 boss hazards
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Speed multipliers keyed by source. The strongest slow wins and slows do not multiply together, so standing
/// in two overlapping shadows is as slow as the slowest one, never close to frozen.
/// </summary>
public sealed class SpeedModifierStack
{
    private readonly Dictionary<object, float> modifiers = new();

    /// <summary>Combined multiplier: 1 with no modifiers, otherwise the smallest one.</summary>
    public float Multiplier { get; private set; } = 1f;

    /// <summary>Sets the multiplier for a source (clamped to 0 or more); replaces any earlier value.</summary>
    public void Set(object source, float multiplier)
    {
        if (source == null)
            return;
        modifiers[source] = Mathf.Max(0f, multiplier);
        Recalculate();
    }

    /// <summary>Removes a source's multiplier.</summary>
    public void Remove(object source)
    {
        if (source != null && modifiers.Remove(source))
            Recalculate();
    }

    /// <summary>Removes every multiplier (e.g. on death).</summary>
    public void Clear()
    {
        modifiers.Clear();
        Multiplier = 1f;
    }

    /// <summary>Recomputes the combined multiplier.</summary>
    private void Recalculate()
    {
        var result = 1f;
        foreach (var value in modifiers.Values)
            result = Mathf.Min(result, value);
        Multiplier = result;
    }
}
