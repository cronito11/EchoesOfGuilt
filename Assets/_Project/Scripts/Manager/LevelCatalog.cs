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
    }

    [SerializeField] private Entry[] entries;

    public string GetDisplayName(string sceneName)
    {
        if (entries != null)
        {
            foreach (var entry in entries)
            {
                if (entry != null &&
                    string.Equals(entry.sceneName, sceneName, StringComparison.Ordinal))
                {
                    return entry.displayName;
                }
            }
        }

        Debug.LogError($"No level title is configured for scene '{sceneName}'.", this);
        return sceneName;
    }
}
