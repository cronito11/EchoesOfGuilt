/*
 * Program:        Echoes of Guilt
 * File:           DropTable.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-10-31
 * Description:    Serializable weighted random drop table for pickups.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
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

    /// <summary>Picks a random entry based on weight.</summary>
    public PickupBase Roll()
    {
        if (entries == null || entries.Length == 0)
            return null;
        if (UnityEngine.Random.value > dropChance)
            return null;

        float total = 0f;
        foreach (var entry in entries)
            if (entry.Prefab != null && entry.Weight > 0f)
                total += entry.Weight;

        if (total <= 0f)
            return null;

        // Pick a random point in [0, total) and walk the entries until the weights pass it.
        float roll = UnityEngine.Random.value * total;
        foreach (var entry in entries)
        {
            if (entry.Prefab == null || entry.Weight <= 0f)
                continue;

            roll -= entry.Weight;
            if (roll <= 0f)
                return entry.Prefab;
        }
        return null;
    }
}
