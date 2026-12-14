/*
 * Program:        Echoes of Guilt
 * File:           LingeringZoneSettings.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Tunable values for a lingering hazard zone (slow, sanity drain, duration).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
using System;
using UnityEngine;

/// <summary>How a lingering zone affects whoever stands in it, and for how long it stays.</summary>
[Serializable]
public struct LingeringZoneSettings
{
    [Tooltip("Move speed multiplier while inside (0.5 = half speed, 1 = no slow).")]
    [Range(0f, 1f)] public float slowMultiplier;
    [Tooltip("Sanity lost per second while inside.")]
    [Min(0f)] public float sanityPerSecond;
    [Tooltip("Seconds between sanity drains (drains in steps so the sanity glitch effect does not play every frame).")]
    [Min(0.05f)] public float tickInterval;
    [Tooltip("Seconds the zone stays before it disappears. May be longer than the attack phase.")]
    [Min(0.1f)] public float duration;

    /// <summary>Reasonable starting values.</summary>
    public static LingeringZoneSettings Default => new()
    {
        slowMultiplier = 0.5f,
        sanityPerSecond = 5f,
        tickInterval = 0.5f,
        duration = 4f,
    };
}
