/*
 * Program:        Echoes of Guilt
 * File:           PlayerCarryOver.cs
 * Author:         Chiayi Lin
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    Carries the player's health and sanity from one boss level into the next.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin          Add difficulty rules
 *   2026-12-03  Chiayi Lin          Add difficulty effect
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>Health and sanity carried into upcoming levels across scene loads.</summary>
public sealed class PlayerCarryOver
{
    /// <summary>Health and sanity a level starts with.</summary>
    private readonly struct StartValues
    {
        public readonly float Health;
        public readonly float Sanity;

        /// <summary>Stores the start values.</summary>
        public StartValues(float health, float sanity)
        {
            Health = health;
            Sanity = sanity;
        }
    }

    private readonly Dictionary<string, StartValues> startValues = new();

    /// <summary>Works out the next level's start values from the player's values at the win.</summary>
    public void RecordWin(string nextScene, Health health, Sanity sanity, DifficultyConfig.Rules rules)
    {
        if (string.IsNullOrEmpty(nextScene) || health == null || sanity == null || rules == null)
            return;

        switch (rules.recovery)
        {
            case BetweenBosses.PartialRecover:
                startValues[nextScene] = new StartValues(
                    Mathf.Min(health.Current + health.Maximum * rules.healthRecoverPercent, health.Maximum),
                    Mathf.Min(sanity.Current + sanity.Maximum * rules.sanityRecoverPercent, sanity.Maximum));
                break;

            case BetweenBosses.Carry:
                // At least 1 health so the next fight doesn't start dead.
                startValues[nextScene] = new StartValues(Mathf.Max(health.Current, 1f), sanity.Current);
                break;

            default:
                // Full restore: no entry, the level starts at full.
                startValues.Remove(nextScene);
                break;
        }
    }

    /// <summary>Gets the start values for a level, if it has any.</summary>
    public bool TryGet(string scene, out float health, out float sanity)
    {
        if (!string.IsNullOrEmpty(scene) && startValues.TryGetValue(scene, out StartValues values))
        {
            health = values.Health;
            sanity = values.Sanity;
            return true;
        }

        health = 0f;
        sanity = 0f;
        return false;
    }

    /// <summary>Forgets everything (a new run starts at full).</summary>
    public void Clear()
    {
        startValues.Clear();
    }

        /// <summary>Sets the start values for a level directly.</summary>
        public void Set(string scene, float health, float sanity)
    {
        if (string.IsNullOrEmpty(scene))
            return;

        startValues[scene] = new StartValues(health, sanity);
    }
}
