/*
 * Program:        Echoes of Guilt
 * File:           FallingFistsAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Boss attack: fists fall down a random arena column after a warning.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-07  Yu-Hsuan Chen  Add BossTelegraph
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-16  Yu-Hsuan Chen  Use shared ArenaLayout and RandomPick
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 *   2026-12-04  Siying Li      Impact sound
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>Attack data for "Falling Fists": a fist falls down one random column of the arena.</summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Falling Fists")]
public sealed class FallingFistsAttackData : BossAttackData
{
    public ProjectileAttackData fist;
    [Min(1)] public int columnCount = 3;
    public float columnWidth = 1f;
    [Tooltip("One-shot effect where a fist hits the ground (bottom of the arena).")]
    public GameObject impactVfx;
    [Min(0f)] public float impactVfxDuration = 0.8f;
    [Tooltip("After emission stops, longest time the impact may keep fading before it is cleared.")]
    [Min(0f)] public float impactVfxFadeTime = 0.5f;
    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Runtime of the Falling Fists attack.</summary>
    private sealed class Run : BossAttackRun
    {
        /// <summary>A fist that is falling, with the time it will hit the ground.</summary>
        private struct PendingImpact
        {
            public ProjectileBase Hazard;
            public Vector3 Point;
            public float Time;
        }

        private readonly FallingFistsAttackData data;
        private readonly List<int> columns = new();
        private readonly List<PendingImpact> pending = new();
        private float elapsed;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, FallingFistsAttackData data) : base(context) => this.data = data;

        /// <summary>Picks a random column and shows its warning.</summary>
        public override void BeginTelegraph()
        {
            RandomPick.Distinct(data.columnCount, 1, columns);
            foreach (var column in columns)
            {
                ColumnRect(column, out var center, out var size);
                Context.ShowTelegraph(center, size, data.telegraphDuration, data.telegraphOverride);
            }
        }

        /// <summary>Spawns a fist at the top of each column, pointing down, and works out when it will land.</summary>
        public override void BeginAttack()
        {
            pending.Clear();
            elapsed = 0f;
            if (data.fist == null) return;

            var top = ArenaLayout.Top(Context.ArenaCenter, Context.ArenaSize);
            var ground = ArenaLayout.Bottom(Context.ArenaCenter, Context.ArenaSize);
            foreach (var column in columns)
            {
                ColumnRect(column, out var center, out _);
                var position = new Vector3(center.x, top, Context.ArenaCenter.z);
                // Projectiles move along +X, so rotate +X to point down.
                var hazard = Context.FireHazard(data.fist, position, Quaternion.FromToRotation(Vector3.right, Vector3.down));
                if (data.fist.speed > 0f)
                    pending.Add(new PendingImpact
                    {
                        Hazard = hazard,
                        Point = new Vector3(center.x, ground, Context.ArenaCenter.z),
                        Time = (top - ground) / data.fist.speed,
                    });
            }
        }

        /// <summary>Spawns impact VFX and removes each fist when it reaches the ground.</summary>
        public override void TickAttack(float deltaTime)
        {
            elapsed += deltaTime;
            for (var i = pending.Count - 1; i >= 0; i--)
            {
                var impact = pending[i];
                if (elapsed < impact.Time)
                    continue;
                TimedVfx.Spawn(data.impactVfx, impact.Point, Quaternion.identity, data.impactVfxDuration, null, data.impactVfxFadeTime);
                Context.PlaySfx(data.impactSfx);
                Context.DespawnHazard(impact.Hazard); // stop it falling through the floor
                pending.RemoveAt(i);
            }
        }

        /// <summary>Draws the selected columns in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.yellow;
            foreach (var column in columns)
            {
                ColumnRect(column, out var center, out var size);
                Gizmos.DrawWireCube(center, size);
            }
        }

        /// <summary>Gets the centre and size of a column.</summary>
        private void ColumnRect(int column, out Vector3 center, out Vector3 size)
            => ArenaLayout.Column(Context.ArenaCenter, Context.ArenaSize, column, data.columnCount, data.columnWidth,
                out center, out size);
    }
}
