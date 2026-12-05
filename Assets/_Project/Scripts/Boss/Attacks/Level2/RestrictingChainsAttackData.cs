/*
 * Program:        Echoes of Guilt
 * File:           RestrictingChainsAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level2 boss attack: chains cover most of the arena width, leaving one visible safe region.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-12-04  Siying Li      Impact sound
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

    [Header("Ground Marker")]
    [Tooltip("Strip shown on the floor under each chain during the warning and the attack, so its edges are clear. " +
             "Leave empty to use the boss's default warning.")]
    public BossTelegraph groundMarker;
    [Tooltip("Height of the floor strip.")]
    [Min(0.01f)] public float groundMarkerHeight = 0.3f;
    [Tooltip("Moves the strip up (+) or down (-) from the bottom of the arena to sit on the floor.")]
    public float groundMarkerYOffset = 0f;
    [Tooltip("Flat floor effect (e.g. Hovl 'Magic circle') stretched along X to each chain's width, shown from the " +
             "warning until the attack ends. When set, it replaces the floor strip above.")]
    public GameObject groundMarkerVfx;
    [Tooltip("Diameter of the effect at scale 1 (Hovl 'Magic circle' = 3, 'Magic circle 2' = 4).")]
    [Min(0.01f)] public float groundMarkerVfxDiameter = 3f;
    [Tooltip("Scale of the effect in depth (Z) and height (Y); X is set from the chain width.")]
    [Min(0.01f)] public float groundMarkerVfxDepthScale = 1f;
    [Tooltip("Seconds the effect may keep fading after the attack ends before it is removed.")]
    [Min(0f)] public float groundMarkerVfxFadeTime = 0.2f;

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
            {
                Context.ShowTelegraph(region, data.telegraphDuration, data.telegraphOverride);
                // The floor effect appears with the attack itself; only the plain strip is shown as a warning.
                if (data.groundMarkerVfx == null)
                    Context.ShowTelegraph(GroundRegion(region), data.telegraphDuration, data.groundMarker);
            }
            // Checked here because a null prefab would fall back to the boss's red warning.
            if (data.safeZoneTelegraph != null)
                Context.ShowTelegraph(safeRegion, data.telegraphDuration, data.safeZoneTelegraph);
        }

        /// <summary>Spawns a chain over every marked region and keeps its floor strip visible while it strikes.</summary>
        public override void BeginAttack()
        {
            Context.PlaySfx(data.impactSfx);
            foreach (var region in chains)
            {
                if (data.chain != null)
                    Context.FireHazardInRegion(data.chain, region);
                // The telegraph-phase warnings were just cleared, so mark the floor again for the attack.
                if (data.groundMarkerVfx != null)
                    SpawnGroundVfx(region);
                else
                    Context.ShowTelegraph(GroundRegion(region), data.attackDuration, data.groundMarker);
            }
        }

        /// <summary>
        /// Plays the floor effect under a chain, stretched along X to the chain's width, for the attack's
        /// duration so it appears and disappears together with the chain.
        /// </summary>
        private void SpawnGroundVfx(ArenaRegion region)
        {
            var ground = new Vector3(region.Center.x, region.Bottom + data.groundMarkerYOffset, region.Center.z);
            var duration = data.attackDuration;
            var vfx = TimedVfx.Spawn(data.groundMarkerVfx, ground, Quaternion.identity, duration, null,
                data.groundMarkerVfxFadeTime);
            if (vfx == null)
                return;

            // The circle's particles use hierarchy scaling, so scaling the root turns it into an ellipse.
            var depth = data.groundMarkerVfxDepthScale;
            vfx.transform.localScale = new Vector3(region.Size.x / data.groundMarkerVfxDiameter, depth, depth);
        }

        /// <summary>Thin strip at the bottom of a region, used to mark the chain's edges on the floor.</summary>
        private ArenaRegion GroundRegion(ArenaRegion region)
        {
            var height = data.groundMarkerHeight;
            var center = new Vector3(region.Center.x, region.Bottom + data.groundMarkerYOffset + height * 0.5f,
                region.Center.z);
            return new ArenaRegion(center, new Vector3(region.Size.x, height, region.Size.z));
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
