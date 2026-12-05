/*
 * Program:        Echoes of Guilt
 * File:           ProtectiveShieldAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level2 boss attack: a full-height shield is launched across the arena toward the player.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-12-04  Siying Li      Impact sound
 */
using UnityEngine;

/// <summary>
/// "Protective Shield": a shield spanning the arena height sweeps across it. The player survives by dashing
/// through it (dash invulnerability) or, when a gap is set, by standing in the gap.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level2/Protective Shield")]
public sealed class ProtectiveShieldAttackData : BossAttackData
{
    // Projectiles move along local +X. Turning around Z (not Y) keeps one-sided quads facing the camera, but it
    // also turns local up into world down, so the gap offset is flipped for a left-moving shield.
    private static readonly Quaternion FacingLeft = Quaternion.Euler(0f, 0f, 180f);

    [Tooltip("LinearProjectile + ShieldWallHazard, with despawnWhenBlocked OFF so dashing passes through. " +
             "Damages Health and Sanity. Lifetime should be about arena width / speed.")]
    public ProjectileAttackData shield;
    [Tooltip("Launch from the side farther from the player, so there is time to react. Off = random side.")]
    public bool launchFromFarSide = true;
    [Tooltip("Width of the warning strip at the launch edge.")]
    [Min(0.1f)] public float launchWarningWidth = 1f;

    [Header("Gap (optional)")]
    [Tooltip("Height of the opening in the shield. 0 = solid shield (dash is the only way through).")]
    [Min(0f)] public float gapHeight;
    [Tooltip("Smallest distance between the gap and the arena's top or bottom.")]
    [Min(0f)] public float gapEdgeMargin = 0.5f;
    [Tooltip("Warning shown along the gap's path (use a calm colour). Leave empty to not mark it.")]
    public BossTelegraph gapTelegraph;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Runtime of the Protective Shield attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly ProtectiveShieldAttackData data;
        private float launchX;
        private bool movingLeft;
        private float gapY;
        private ArenaRegion launchWarning;
        private ArenaRegion gapPath;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, ProtectiveShieldAttackData data) : base(context) => this.data = data;

        private bool HasGap => data.gapHeight > 0f;

        /// <summary>Chooses the launch side and gap, then marks the launch edge and the gap's path.</summary>
        public override void BeginTelegraph()
        {
            var center = Context.ArenaCenter;
            var size = Context.ArenaSize;
            var left = ArenaLayout.Left(center, size);
            var right = ArenaLayout.Right(center, size);

            movingLeft = data.launchFromFarSide && Context.Player != null
                ? Context.Player.position.x < center.x // player on the left: launch from the right
                : Random.value < 0.5f;
            launchX = movingLeft ? right : left;
            var warningEdge = movingLeft ? right - data.launchWarningWidth : left + data.launchWarningWidth;
            ArenaLayout.SpanX(center, size, launchX, warningEdge, out var warnCenter, out var warnSize);
            launchWarning = new ArenaRegion(warnCenter, warnSize);
            Context.ShowTelegraph(launchWarning, data.telegraphDuration, data.telegraphOverride);

            if (!HasGap)
                return;
            var bottom = ArenaLayout.Bottom(center, size) + data.gapEdgeMargin + data.gapHeight * 0.5f;
            var top = ArenaLayout.Top(center, size) - data.gapEdgeMargin - data.gapHeight * 0.5f;
            gapY = top > bottom ? Random.Range(bottom, top) : center.y;
            gapPath = new ArenaRegion(new Vector3(center.x, gapY, center.z),
                new Vector3(size.x, data.gapHeight, ArenaLayout.RegionDepth));
            // Checked here because a null prefab would fall back to the boss's red warning.
            if (data.gapTelegraph != null)
                Context.ShowTelegraph(gapPath, data.telegraphDuration, data.gapTelegraph);
        }

        /// <summary>Launches the shield from the chosen edge toward the other side.</summary>
        public override void BeginAttack()
        {
            Context.PlaySfx(data.impactSfx);
            if (data.shield == null) return;
            var center = Context.ArenaCenter;
            var position = new Vector3(launchX, center.y, center.z);
            var hazard = Context.FireHazard(data.shield, position, movingLeft ? FacingLeft : Quaternion.identity);
            if (hazard == null) return;

            if (hazard.TryGetComponent(out ShieldWallHazard wall))
            {
                var worldOffset = HasGap ? gapY - center.y : 0f;
                var localOffset = movingLeft ? -worldOffset : worldOffset; // see FacingLeft
                wall.Configure(Context.ArenaSize.y, localOffset, HasGap ? data.gapHeight : 0f);
            }
            else
                hazard.ApplySize(new Vector3(1f, Context.ArenaSize.y, 1f));
        }

        /// <summary>Draws the launch edge and the gap path in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            launchWarning.DrawGizmo();
            if (!HasGap) return;
            Gizmos.color = Color.green;
            gapPath.DrawGizmo();
        }
    }
}
