/*
 * Program:        Echoes of Guilt
 * File:           DeathSequenceTiming.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-12
 * Description:    Timing settings for the wait between a death and the end menu.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 */
using System;
using UnityEngine;

[Serializable]
/// <summary>How long the encounter waits after a death before showing the end menu.</summary>
public struct DeathSequenceTiming
{
    [Tooltip("Extra pause after the death animation finishes before the menu appears.")]
    [Min(0f)] public float menuDelay;
    [Tooltip("Safety limit: end the encounter after this many seconds even if the death animation never reports finishing.")]
    [Min(0f)] public float maxWait;

    public static DeathSequenceTiming Default => new() { menuDelay = 0.5f, maxWait = 8f };
}
