/*
 * Program:        Echoes of Guilt
 * File:           RumourWavesAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Boss attack: a wave sweeps across one random horizontal lane of the arena.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-07  Yu-Hsuan Chen  Add BossTelegraph
 *   2026-11-07  Yu-Hsuan Chen  Add RumourWave VFX for Level1Boss
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-16  Yu-Hsuan Chen  Use shared ArenaLayout and RandomPick
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 *   2026-12-04  Siying Li      Impact sound
 */
using UnityEngine;

/// <summary>Attack data for "Rumour Waves": a wave crosses the arena along one random horizontal lane.</summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Rumour Waves")]
public sealed class RumourWavesAttackData : BossAttackData
{
    public ProjectileAttackData wave;
    [Min(1)] public int laneCount = 3;
    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Runtime of the Rumour Waves attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly RumourWavesAttackData data;
        private int lane;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, RumourWavesAttackData data) : base(context) => this.data = data;

        /// <summary>Picks a random lane and shows its warning.</summary>
        public override void BeginTelegraph()
        {
            lane = RandomPick.Index(data.laneCount);
            LaneRect(out var center, out var size);
            Context.ShowTelegraph(center, size, data.telegraphDuration, data.telegraphOverride);
        }

        /// <summary>Spawns the wave at the left edge of the arena in the chosen lane.</summary>
        public override void BeginAttack()
        {
            Context.PlaySfx(data.impactSfx);
            if (data.wave == null) return;
            LaneRect(out var center, out var size);
            var position = new Vector3(ArenaLayout.Left(Context.ArenaCenter, Context.ArenaSize), center.y, Context.ArenaCenter.z);
            var hazard = Context.FireHazard(data.wave, position, Quaternion.identity);
            // Stretch the wave to cover the whole lane so the hitbox matches the telegraph.
            hazard.ApplySize(size);
        }

        /// <summary>Draws the chosen lane in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            LaneRect(out var center, out var size);
            Gizmos.DrawWireCube(center, size);
        }

        /// <summary>Gets the centre and size of the current lane.</summary>
        private void LaneRect(out Vector3 center, out Vector3 size)
            => ArenaLayout.Lane(Context.ArenaCenter, Context.ArenaSize, lane, data.laneCount, out center, out size);
    }
}
