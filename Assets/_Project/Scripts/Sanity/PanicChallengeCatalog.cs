/*
 * Program:        Echoes of Guilt
 * File:           PanicChallengeCatalog.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    ScriptableObject mapping each panic challenge type to one or more prefabs.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 */
using System;
using UnityEngine;

/// <summary>Data asset listing the prefabs for each challenge type.</summary>
[CreateAssetMenu(menuName = "Game/Panic/Challenge Catalog")]
public sealed class PanicChallengeCatalog : ScriptableObject
{
    /// <summary>One prefab for one challenge type.</summary>
    [Serializable]
    private struct Entry
    {
        public PanicChallengeType Type;
        public PanicChallenge Prefab;
        public float Duration;
    }

    [SerializeField] private Entry[] entries = Array.Empty<Entry>();

    /// <summary>True when at least one prefab is registered for the type.</summary>
    public bool Has(PanicChallengeType type)
    {
        foreach (var entry in entries)
        {
            if (entry.Type == type && entry.Prefab != null)
                return true;
        }

        return false;
    }

    /// <summary>Picks a random prefab for a type.</summary>
    public (PanicChallenge prefab, float duration) GetPrefab(PanicChallengeType type)
    {
        // First count the matching prefabs, then pick one at random.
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
                return (entry.Prefab, entry.Duration);
        }

        throw new InvalidOperationException("Challenge selection failed.");
    }
}