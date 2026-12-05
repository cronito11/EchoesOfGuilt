/*
 * Program:        Echoes of Guilt
 * File:           GraspingShadowsAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level2 boss attack: hand-shaped shadows spread over floor segments, slowing and draining sanity.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-12-04  Siying Li      Impact sound
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Grasping Shadows": random floor segments are marked, then covered by lingering shadow zones that slow
/// the player and drain sanity while they stand in them.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level2/Grasping Shadows")]
public sealed class GraspingShadowsAttackData : BossAttackData
{
    [Tooltip("Pooled zone prefab (LingeringZoneHazard + trigger BoxCollider + BoxHazardSizer).")]
    public LingeringZoneHazard zonePrefab;
    [Tooltip("How many equal segments the floor is split into.")]
    [Min(1)] public int segmentCount = 6;
    [Tooltip("How many of those segments get a shadow.")]
    [Min(1)] public int shadowCount = 2;
    [Tooltip("Height of each shadow above the floor (taller = harder to jump over).")]
    [Min(0.1f)] public float floorHeight = 1f;
    public LingeringZoneSettings zone = LingeringZoneSettings.Default;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Runtime of the Grasping Shadows attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly GraspingShadowsAttackData data;
        private readonly List<int> picked = new();
        private readonly List<ArenaRegion> regions = new();
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, GraspingShadowsAttackData data) : base(context) => this.data = data;

        /// <summary>Picks the floor segments and marks them.</summary>
        public override void BeginTelegraph()
        {
            RandomPick.Distinct(data.segmentCount, data.shadowCount, picked);
            regions.Clear();
            foreach (var index in picked)
            {
                ArenaLayout.FloorStrip(Context.ArenaCenter, Context.ArenaSize, index, data.segmentCount,
                    data.floorHeight, out var center, out var size);
                var region = new ArenaRegion(center, size);
                regions.Add(region);
                Context.ShowTelegraph(region, data.telegraphDuration, data.telegraphOverride);
            }
        }

        /// <summary>Spawns a shadow zone on every marked segment.</summary>
        public override void BeginAttack()
        {
            Context.PlaySfx(data.impactSfx);
            if (data.zonePrefab == null) return;
            foreach (var region in regions)
            {
                var zone = Context.SpawnHazard(data.zonePrefab, region.Center, Quaternion.identity);
                if (zone != null)
                    zone.Begin(data.zone, region.Size);
            }
        }

        /// <summary>Draws the chosen segments in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = new Color(0.5f, 0f, 1f);
            foreach (var region in regions)
                region.DrawGizmo();
        }
    }
}
