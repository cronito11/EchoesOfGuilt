/*
 * Program:        Echoes of Guilt
 * File:           DifficultyConfig.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-03
 * Description:    Data asset with the gameplay rules for each difficulty.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty rules
 *   2026-12-03  Chiayi Lin  Add difficulty effect
 */
using System;
using UnityEngine;

/// <summary>Per-difficulty rules: damage taken, recovery between bosses and memory fragments.</summary>
[CreateAssetMenu(menuName = "Game/Difficulty Config")]
public class DifficultyConfig : ScriptableObject
{
    /// <summary>The rules for one difficulty.</summary>
    [Serializable]
    public sealed class Rules
    {
        [Tooltip("Multiplies the damage the player takes from boss attacks.")]
        [Min(0f)] public float damageMultiplier = 1f;

        [Tooltip("What happens to health and sanity when moving on to the next boss.")]
        public BetweenBosses recovery = BetweenBosses.PartialRecover;

        [Tooltip("Partial Recover only: health gained, as a fraction of max health.")]
        [Range(0f, 1f)] public float healthRecoverPercent = 0.5f;

        [Tooltip("Partial Recover only: sanity gained, as a fraction of max sanity.")]
        [Range(0f, 1f)] public float sanityRecoverPercent = 0.5f;

        [Tooltip("Whether memory fragments can spawn.")]
        public bool memoryFragments = true;
    }

    public Rules easy = new Rules
    {
        damageMultiplier = 0.8f,
        recovery = BetweenBosses.FullRestore,
        memoryFragments = false
    };

    // Medium recovery amounts are placeholders (design: "amounts TBD").
    public Rules medium = new Rules
    {
        damageMultiplier = 1f,
        recovery = BetweenBosses.PartialRecover,
        healthRecoverPercent = 0.5f,
        sanityRecoverPercent = 0.5f,
        memoryFragments = true
    };

    public Rules hard = new Rules
    {
        damageMultiplier = 1.5f,
        recovery = BetweenBosses.Carry,
        memoryFragments = true
    };

    /// <summary>Gets the rules for a difficulty.</summary>
    public Rules Get(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return easy;
            case Difficulty.Hard: return hard;
            default: return medium;
        }
    }
}
