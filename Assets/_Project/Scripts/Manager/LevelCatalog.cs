/*
 * Program:        Echoes of Guilt
 * File:           LevelCatalog.cs
 * Author:         Chiayi Lin
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    ScriptableObject listing each level scene with its display name and boss.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Chiayi Lin          Add Level2Scene
 *   2026-11-12  Yu-Hsuan Chen       Add Encounter scripts
 *   2026-11-27  Chiayi Lin          Add next level in EndMenu and modify PauseMenu
 *   2026-12-05  Ernest Kukurudziak  Add resting level, cutscene levels fields
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */
using System;
using UnityEngine;

/// <summary>Data asset listing the levels: scene name, display name and boss.</summary>
[CreateAssetMenu(menuName = "Game/Level Catalog")]
public sealed class LevelCatalog : ScriptableObject
{
    /// <summary>One level entry.</summary>
    [SerializeField] public string restRoomScene = "BetweenLevelScene";
    [Serializable]
    public sealed class Entry
    {
        public string sceneName;
        public string displayName;
        [Tooltip("The boss fought in this level.")]
        public BossData bossData;
        [Tooltip("Scene the bed loads after this level is beaten. Empty = next level.")]
        public string afterRestScene;
    }

    [SerializeField] private Entry[] entries;

    /// <summary>Gets the display name of a level.</summary>
    public string GetDisplayName(string sceneName)
    {
        var entry = FindEntry(sceneName);
        if (entry != null)
            return entry.displayName;

        Debug.LogError($"No level title is configured for scene '{sceneName}'.", this);
        return sceneName;
    }

    /// <summary>The scene after the given one in the catalog, or null if it is the last.</summary>
    public string GetNextLevel(string sceneName)
    {
        if (entries == null)
            return null;

        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry != null && string.Equals(entry.sceneName, sceneName, StringComparison.Ordinal))
            {
                int nextIndex = i + 1;
                if (nextIndex < entries.Length)
                {
                    var nextEntry = entries[nextIndex];
                    if (nextEntry != null)
                        return nextEntry.sceneName;
                }
                break;
            }
        }
        return null;
    }

    /// <summary>The scene to load after resting: the level's cutscene, or the next level.</summary>
    //get the cutscene for the beaten level
    public string GetAfterRestScene(string beatenLevel)
    {
        var entry = FindEntry(beatenLevel);
        if (entry != null && !string.IsNullOrEmpty(entry.afterRestScene))
            return entry.afterRestScene;
        return GetNextLevel(beatenLevel);
    }

    /// <summary>Gets the boss death timing for a level.</summary>
    public DeathSequenceTiming GetBossDeathTiming(string sceneName)
    {
        var bossData = FindEntry(sceneName)?.bossData;
        return bossData != null ? bossData.deathTiming : DeathSequenceTiming.Default;
    }

    /// <summary>Finds the entry for a scene.</summary>
    private Entry FindEntry(string sceneName)
    {
        if (entries == null)
            return null;

        foreach (var entry in entries)
        {
            if (entry != null &&
                string.Equals(entry.sceneName, sceneName, StringComparison.Ordinal))
            {
                return entry;
            }
        }
        return null;
    }
}
