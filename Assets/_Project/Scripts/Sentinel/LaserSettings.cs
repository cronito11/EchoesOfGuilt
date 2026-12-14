/*
 * Program:        Echoes of Guilt
 * File:           LaserSettings.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Tunable values for a laser beam (damage, sanity damage, hit rate, range, widths).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
using System;
using UnityEngine;

/// <summary>How strong a laser beam is and how it looks while charging and firing.</summary>
[Serializable]
public struct LaserSettings
{
    [Tooltip("Health damage per hit.")]
    [Min(0f)] public float damage;
    [Tooltip("Sanity damage per hit.")]
    [Min(0f)] public float sanityDamage;
    [Tooltip("Seconds between hits on the same target while it stays in the beam.")]
    [Min(0.05f)] public float hitInterval;
    [Min(0.1f)] public float range;
    [Tooltip("Beam width while charging (a thin aiming line).")]
    [Min(0f)] public float chargeWidth;
    [Tooltip("Beam width while firing.")]
    [Min(0f)] public float fireWidth;

    /// <summary>Reasonable starting values.</summary>
    public static LaserSettings Default => new()
    {
        damage = 10f,
        sanityDamage = 5f,
        hitInterval = 0.5f,
        range = 15f,
        chargeWidth = 0.03f,
        fireWidth = 0.25f,
    };
}
