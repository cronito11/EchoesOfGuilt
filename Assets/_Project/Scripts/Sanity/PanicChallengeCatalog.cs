using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Panic/Challenge Catalog")]
public sealed class PanicChallengeCatalog : ScriptableObject
{
    [Serializable]
    private struct Entry
    {
        public PanicChallengeType Type;
        public PanicChallenge Prefab;
    }

    [SerializeField] private Entry[] entries = Array.Empty<Entry>();

    public PanicChallenge GetPrefab(PanicChallengeType type)
    {
        int count = 0;

        foreach (var entry in entries)
        {
            if (entry.Type == type && entry.Prefab != null)
                count++;
        }

        if (count == 0)
        {
            throw new InvalidOperationException(
                $"No prefabs registered for challenge '{type}'."
            );
        }

        int selected = UnityEngine.Random.Range(0, count);

        foreach (var entry in entries)
        {
            if (entry.Type != type || entry.Prefab == null)
                continue;

            if (selected-- == 0)
                return entry.Prefab;
        }

        throw new InvalidOperationException("Challenge selection failed.");
    }
}