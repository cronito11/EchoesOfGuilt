/*
 * Program:        Echoes of Guilt
 * File:           BossContextExtensions.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Region-based helpers on IBossContext shared by attacks (telegraph a region, strike a region).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
using UnityEngine;

/// <summary>Helpers that let attacks work with <see cref="ArenaRegion"/> instead of raw centre/size pairs.</summary>
public static class BossContextExtensions
{
    /// <summary>Shows a warning over a region (null prefab = the boss's default warning).</summary>
    public static BossTelegraph ShowTelegraph(this IBossContext context, ArenaRegion region, float duration,
        BossTelegraph prefab = null)
        => context.ShowTelegraph(region.Center, region.Size, duration, prefab);

    /// <summary>Fires a hazard at a region's centre and fits it to the region.</summary>
    public static ProjectileBase FireHazardInRegion(this IBossContext context, ProjectileAttackData attack,
        ArenaRegion region)
    {
        var hazard = context.FireHazard(attack, region.Center, Quaternion.identity);
        hazard.ApplySize(region.Size);
        return hazard;
    }
}
