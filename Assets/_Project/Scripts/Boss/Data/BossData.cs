/*
 * Program:        Echoes of Guilt
 * File:           BossData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-12
 * Description:    ScriptableObject holding a boss's health, timings and phases.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 */
using UnityEngine;

/// <summary>Data asset describing a boss: health, timings and phases.</summary>
[CreateAssetMenu(menuName = "Game/Boss/Boss Data")]
public sealed class BossData : ScriptableObject
{
    public int maxHealth = 100;
    public float introDuration = 2f;
    public float phaseTransitionDuration = 1f;
    public bool invulnerableDuringTransition = true;
    public BossPhaseData[] phases;
    [Tooltip("How long the end menu waits for this boss's death animation.")]
    public DeathSequenceTiming deathTiming = DeathSequenceTiming.Default;
}
