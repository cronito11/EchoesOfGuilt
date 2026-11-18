/*
 * Program:        Echoes of Guilt
 * File:           RestrictingChainsAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Level2 boss attack: chains cover most of the arena width, leaving one visible safe region.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Restricting Chains": a random safe region (a fraction of the arena width) is marked; chains then strike
/// everything else. The safe region can touch an edge, in which case only one chain is needed.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level2/Restricting Chains")]
public sealed class RestrictingChainsAttackData : BossAttackData
{
    // Narrower leftovers are skipped so a safe region touching an edge does not spawn a sliver of chain.
    private const float MinChainWidth = 0.05f;

    [Tooltip("Stationary hazard used for each chain (StationaryProjectile + BoxHazardSizer). " +
             "Chains reduce Health only, so leave its sanity damage at 0.")]
    public ProjectileAttackData chain;
    [Tooltip("Share of the arena width that stays safe.")]
    [Range(0.1f, 0.9f)] public float safeRatio = 1f / 3f;
    [Tooltip("Warning shown over the safe region (use a calm colour). Leave empty to mark only the chains.")]
    public BossTelegraph safeZoneTelegraph;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Runtime of the Restricting Chains attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly RestrictingChainsAttackData data;
        private readonly List<ArenaRegion> chains = new();
        private ArenaRegion safeRegion;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, RestrictingChainsAttackData data) : base(context) => this.data = data;

        /// <summary>Picks the safe region and marks both the chains and the safe region.</summary>
        public override void BeginTelegraph()
        {
            var center = Context.ArenaCenter;
            var size = Context.ArenaSize;
            var left = ArenaLayout.Left(center, size);
            var right = ArenaLayout.Right(center, size);
            var safeWidth = size.x * data.safeRatio;
            var safeMin = Random.Range(left, right - safeWidth);
            var safeMax = safeMin + safeWidth;

            ArenaLayout.SpanX(center, size, safeMin, safeMax, out var safeCenter, out var safeSize);
            safeRegion = new ArenaRegion(safeCenter, safeSize);

            chains.Clear();
            AddChain(left, safeMin);
            AddChain(safeMax, right);

            foreach (var region in chains)
                Context.ShowTelegraph(region, data.telegraphDuration, data.telegraphOverride);
            // Checked here because a null prefab would fall back to the boss's red warning.
            if (data.safeZoneTelegraph != null)
                Context.ShowTelegraph(safeRegion, data.telegraphDuration, data.safeZoneTelegraph);
        }

        /// <summary>Spawns a chain over every marked region.</summary>
        public override void BeginAttack()
        {
            if (data.chain == null) return;
            foreach (var region in chains)
                Context.FireHazardInRegion(data.chain, region);
        }

        /// <summary>Draws the chains (red) and the safe region (green) in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            foreach (var region in chains)
                region.DrawGizmo();
            Gizmos.color = Color.green;
            safeRegion.DrawGizmo();
        }

        /// <summary>Adds a chain between two X positions if it is wide enough to matter.</summary>
        private void AddChain(float xMin, float xMax)
        {
            if (xMax - xMin < MinChainWidth)
                return;
            ArenaLayout.SpanX(Context.ArenaCenter, Context.ArenaSize, xMin, xMax, out var center, out var size);
            chains.Add(new ArenaRegion(center, size));
        }
    }
}
