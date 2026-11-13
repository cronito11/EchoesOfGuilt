using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Level Catalog")]
public sealed class LevelCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        public string sceneName;
        public string displayName;
        [Tooltip("The boss fought in this level.")]
        public BossData bossData;
    }

    [SerializeField] private Entry[] entries;

    public string GetDisplayName(string sceneName)
    {
        var entry = FindEntry(sceneName);
        if (entry != null)
            return entry.displayName;

        Debug.LogError($"No level title is configured for scene '{sceneName}'.", this);
        return sceneName;
    }

    public DeathSequenceTiming GetBossDeathTiming(string sceneName)
    {
        var bossData = FindEntry(sceneName)?.bossData;
        return bossData != null ? bossData.deathTiming : DeathSequenceTiming.Default;
    }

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
