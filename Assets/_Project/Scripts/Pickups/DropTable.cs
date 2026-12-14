/*
 * Program:        Echoes of Guilt
 * File:           DropTable.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-03
 * Description:    Serializable weighted random drop table for pickups.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-12-02  Chiayi Lin     Roll can skip entries (memory fragments on Easy)
 *   2026-12-03  Chiayi Lin     Add difficulty effect
 */
using System;
using UnityEngine;

/// <summary>Weighted random table that decides which pickup (if any) drops.</summary>
[Serializable]
public class DropTable
{
    /// <summary>One possible drop and its relative chance.</summary>
    [Serializable]
    public struct Entry
    {
        public PickupBase Prefab;
        public float Weight;
    }

    [SerializeField] private Entry[] entries;
    [SerializeField, Range(0f, 1f)] private float dropChance = 1f;

    /// <summary>Picks a random entry based on weight. Entries that <paramref name="allowed"/> rejects are skipped.</summary>
    public PickupBase Roll(Func<PickupBase, bool> allowed = null)
    {
        if (entries == null || entries.Length == 0)
            return null;
        if (UnityEngine.Random.value > dropChance)
            return null;

        float total = 0f;
        foreach (var entry in entries)
            if (IsUsable(entry, allowed))
                total += entry.Weight;

        if (total <= 0f)
            return null;

        // Pick a random point in [0, total) and walk the entries until the weights pass it.
        float roll = UnityEngine.Random.value * total;
        foreach (var entry in entries)
        {
            if (!IsUsable(entry, allowed))
                continue;

            roll -= entry.Weight;
            if (roll <= 0f)
                return entry.Prefab;
        }
        return null;
    }

    /// <summary>True if the entry has a prefab, a positive weight and is allowed.</summary>
    private static bool IsUsable(Entry entry, Func<PickupBase, bool> allowed)
    {
        return entry.Prefab != null && entry.Weight > 0f && (allowed == null || allowed(entry.Prefab));
    }
}
