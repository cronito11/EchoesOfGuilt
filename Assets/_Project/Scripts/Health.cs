/*
 * Program:        Echoes of Guilt
 * File:           Health.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    Plain C# health model with clamping, death and change events.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-10-31  Yu-Hsuan Chen               Add random drop table and pickups
 *   2026-11-07  Yu-Hsuan Chen               Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-12  Siying Li                   Add HUD hp, sanity bars, message box
 */
using System;

/// <summary>Health value from 0 to Maximum, with change and death events. Used by the player and the boss.</summary>
public sealed class Health
{
    public float Current { get; private set; }
    public float Maximum { get; }
    public bool IsDead => Current <= 0f;

    public event Action OnDeath;
    public event Action<float> OnChanged;

    /// <summary>Creates a health model at full health.</summary>
    public Health(float maximum)
        : this(maximum, maximum)
    {
    }

    /// <summary>Creates a health model with a starting value.</summary>
    public Health(float maximum, float current)
    {
        if (maximum <= 0f)
            throw new ArgumentOutOfRangeException(nameof(maximum));

        Maximum = maximum;
        Current = Math.Clamp(current, 0f, maximum);
    }

    /// <summary>Adds (or removes) health; raises OnDeath on reaching zero. Does nothing once dead.</summary>
    public void Add(float amount)
    {
        if (IsDead)
            return;

        Current = Math.Clamp(Current + amount, 0f, Maximum);
        UnityEngine.Debug.Log($"Health changed by {amount}. Current health: {Current}/{Maximum}");
        OnChanged?.Invoke(Current);

        if (IsDead)
            OnDeath?.Invoke();
    }

    /// <summary>Brings a dead character back with some health.</summary>
    public void Revive(float amount)
    {
        if (!IsDead)
            return;

        Current = Math.Clamp(amount, 0f, Maximum);
        OnChanged?.Invoke(Current);
    }

    /// <summary>Brings a dead character back with full health.</summary>
    public void Revive()
     => Revive(Maximum);

}