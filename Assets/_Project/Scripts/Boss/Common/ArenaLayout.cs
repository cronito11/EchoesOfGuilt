/*
 * Program:        Echoes of Guilt
 * File:           ArenaLayout.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Geometry helpers that split the boss arena into columns, lanes, floor strips and spans.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Extract shared arena geometry for Level2 boss attacks
 */
using UnityEngine;

/// <summary>
/// Splits the arena box (centre + size) into regions used by attacks and telegraphs.
/// Every region keeps the arena's Z and uses a thin depth so it reads as a flat 2.5D area.
/// </summary>
public static class ArenaLayout
{
    /// <summary>Depth given to every region (the game plays on a flat plane).</summary>
    public const float RegionDepth = 0.1f;

    /// <summary>X of the arena's left edge.</summary>
    public static float Left(Vector3 arenaCenter, Vector3 arenaSize) => arenaCenter.x - arenaSize.x * 0.5f;
    /// <summary>X of the arena's right edge.</summary>
    public static float Right(Vector3 arenaCenter, Vector3 arenaSize) => arenaCenter.x + arenaSize.x * 0.5f;
    /// <summary>Y of the arena's top edge.</summary>
    public static float Top(Vector3 arenaCenter, Vector3 arenaSize) => arenaCenter.y + arenaSize.y * 0.5f;
    /// <summary>Y of the arena's bottom edge (the ground).</summary>
    public static float Bottom(Vector3 arenaCenter, Vector3 arenaSize) => arenaCenter.y - arenaSize.y * 0.5f;

    /// <summary>
    /// Full-height column <paramref name="index"/> of <paramref name="count"/> evenly spaced columns.
    /// The column is centred in its slot and is <paramref name="width"/> wide.
    /// </summary>
    public static void Column(Vector3 arenaCenter, Vector3 arenaSize, int index, int count, float width,
        out Vector3 center, out Vector3 size)
    {
        count = Mathf.Max(1, count);
        var x = Left(arenaCenter, arenaSize) + arenaSize.x * (index + 0.5f) / count;
        center = new Vector3(x, arenaCenter.y, arenaCenter.z);
        size = new Vector3(width, arenaSize.y, RegionDepth);
    }

    /// <summary>Full-width horizontal lane <paramref name="index"/> of <paramref name="count"/> (0 = bottom).</summary>
    public static void Lane(Vector3 arenaCenter, Vector3 arenaSize, int index, int count,
        out Vector3 center, out Vector3 size)
    {
        count = Mathf.Max(1, count);
        var y = Bottom(arenaCenter, arenaSize) + arenaSize.y * (index + 0.5f) / count;
        center = new Vector3(arenaCenter.x, y, arenaCenter.z);
        size = new Vector3(arenaSize.x, arenaSize.y / count, RegionDepth);
    }

    /// <summary>
    /// Floor segment <paramref name="index"/> of <paramref name="count"/>: a strip <paramref name="height"/> tall
    /// sitting on the arena's bottom edge.
    /// </summary>
    public static void FloorStrip(Vector3 arenaCenter, Vector3 arenaSize, int index, int count, float height,
        out Vector3 center, out Vector3 size)
    {
        count = Mathf.Max(1, count);
        var width = arenaSize.x / count;
        var x = Left(arenaCenter, arenaSize) + width * (index + 0.5f);
        center = new Vector3(x, Bottom(arenaCenter, arenaSize) + height * 0.5f, arenaCenter.z);
        size = new Vector3(width, height, RegionDepth);
    }

    /// <summary>Full-height region between two X positions (order does not matter).</summary>
    public static void SpanX(Vector3 arenaCenter, Vector3 arenaSize, float xMin, float xMax,
        out Vector3 center, out Vector3 size)
    {
        if (xMax < xMin)
            (xMin, xMax) = (xMax, xMin);
        center = new Vector3((xMin + xMax) * 0.5f, arenaCenter.y, arenaCenter.z);
        size = new Vector3(xMax - xMin, arenaSize.y, RegionDepth);
    }
}
