using System;
using UnityEngine;

[Serializable]
public class DropTable
{
    [Serializable]
    public struct Entry
    {
        public PickupBase Prefab;
        public float Weight;
    }

    [SerializeField] private Entry[] entries;
    [SerializeField, Range(0f, 1f)] private float dropChance = 1f;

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
