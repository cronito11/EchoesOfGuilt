/*
 * Program:        Echoes of Guilt
 * File:           Sanity.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Plain C# sanity model with a clamped value and a change event.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-10-31  Yu-Hsuan Chen               Add random drop table and pickups
 *   2026-11-05  Ernest Kukurudziak          change jumping, add dash
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using System;

/// <summary>Sanity value from 0 to Maximum, with a change event.</summary>
public sealed class Sanity
{
    public float Current { get; private set; }
    public float Maximum { get; }

    public event Action<float> OnChanged;

    /// <summary>Creates a sanity model at full sanity.</summary>
    public Sanity(float maximum)
    {
        Maximum = maximum;
        Current = maximum;
    }

    /// <summary>Adds (or subtracts) sanity, clamped between 0 and Maximum.</summary>
    public void Add(float amount)
    {
        Current = Math.Clamp(Current + amount, 0f, Maximum);
        OnChanged?.Invoke(Current);
    }
}