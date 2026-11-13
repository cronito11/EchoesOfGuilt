/*
 * Program:        Echoes of Guilt
 * File:           RumourWavesAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-10
 * Description:    Boss attack: a wave sweeps across one random horizontal lane of the arena.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-07  Yu-Hsuan Chen  Add BossTelegraph
 *   2026-11-07  Yu-Hsuan Chen  Add RumourWave VFX for Level1Boss
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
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
            lane = Random.Range(0, Mathf.Max(1, data.laneCount));
            LaneRect(out var center, out var size);
            Context.ShowTelegraph(center, size, data.telegraphDuration, data.telegraphOverride);
        }

        /// <summary>Spawns the wave at the left edge of the arena in the chosen lane.</summary>
        public override void BeginAttack()
        {
            if (data.wave == null) return;
            LaneRect(out var center, out var size);
            var position = new Vector3(Context.ArenaCenter.x - Context.ArenaSize.x * 0.5f, center.y, Context.ArenaCenter.z);
            var hazard = Context.FireHazard(data.wave, position, Quaternion.identity);
            // Stretch the wave to cover the whole lane so the hitbox matches the telegraph.
            if (hazard != null && hazard.TryGetComponent(out BossWaveBand band))
                band.SetHeight(size.y);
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
        {
            var count = Mathf.Max(1, data.laneCount);
            var y = Context.ArenaCenter.y - Context.ArenaSize.y * 0.5f + Context.ArenaSize.y * (lane + 0.5f) / count;
            center = new Vector3(Context.ArenaCenter.x, y, Context.ArenaCenter.z);
            size = new Vector3(Context.ArenaSize.x, Context.ArenaSize.y / count, 0.1f);
        }
    }
}
