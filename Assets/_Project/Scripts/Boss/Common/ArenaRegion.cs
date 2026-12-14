/*
 * Program:        Echoes of Guilt
 * File:           ArenaRegion.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    A box-shaped area of the boss arena (centre + size) used by attacks and telegraphs.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
using UnityEngine;

/// <summary>An area of the arena that an attack warns about and then hits.</summary>
public readonly struct ArenaRegion
{
    public readonly Vector3 Center;
    public readonly Vector3 Size;

    /// <summary>Creates a region.</summary>
    public ArenaRegion(Vector3 center, Vector3 size)
    {
        Center = center;
        Size = size;
    }

    /// <summary>Y of the region's bottom edge.</summary>
    public float Bottom => Center.y - Size.y * 0.5f;

    /// <summary>Draws the region as a wire box (call inside OnDrawGizmos).</summary>
    public void DrawGizmo() => Gizmos.DrawWireCube(Center, Size);
}
