/*
 * Program:        Echoes of Guilt
 * File:           RandomPick.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Random index helpers (one index, or several distinct indices) used by attack patterns.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Extract shared helpers for Level2 boss attacks
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>Random index helpers for picking columns, lanes or floor segments.</summary>
public static class RandomPick
{
    // Reused buffer so picking does not allocate every attack. Only used on the main thread.
    private static readonly List<int> Scratch = new();

    /// <summary>Returns a random index in [0, total). A total below 1 is treated as 1.</summary>
    public static int Index(int total) => Random.Range(0, Mathf.Max(1, total));

    /// <summary>
    /// Clears <paramref name="result"/> and fills it with <paramref name="count"/> distinct random indices
    /// in [0, total), in random order. Count is clamped to [0, total].
    /// </summary>
    public static void Distinct(int total, int count, List<int> result)
    {
        result.Clear();
        total = Mathf.Max(1, total);
        count = Mathf.Clamp(count, 0, total);

        Scratch.Clear();
        for (var i = 0; i < total; i++)
            Scratch.Add(i);

        // Partial Fisher-Yates shuffle: only the first 'count' slots need to be random.
        for (var i = 0; i < count; i++)
        {
            var j = Random.Range(i, total);
            (Scratch[i], Scratch[j]) = (Scratch[j], Scratch[i]);
            result.Add(Scratch[i]);
        }
    }
}
