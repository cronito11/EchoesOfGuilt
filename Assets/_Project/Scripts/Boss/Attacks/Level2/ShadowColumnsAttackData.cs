/*
 * Program:        Echoes of Guilt
 * File:           ShadowColumnsAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level2 boss attack: vertical shadow columns crush marked columns, optionally one after another.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-12-04  Siying Li      Impact sound
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Shadow Columns": several random columns are marked, then crushed by shadow columns. With a stagger delay
/// they land one after another and each keeps its warning until it lands.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level2/Shadow Columns")]
public sealed class ShadowColumnsAttackData : BossAttackData
{
    [Tooltip("Stationary hazard for each column (StationaryProjectile + BoxHazardSizer). " +
             "Columns reduce Health and Sanity, so set both damage values.")]
    public ProjectileAttackData column;
    [Tooltip("How many slots the arena is split into.")]
    [Min(1)] public int columnCount = 5;
    [Tooltip("How many of those slots are crushed.")]
    [Min(1)] public int strikeCount = 2;
    public float columnWidth = 1f;
    [Tooltip("Seconds between two columns landing. 0 = all at once.")]
    [Min(0f)] public float staggerDelay = 0.3f;
    [Tooltip("One-shot effect where a column hits the ground.")]
    public GameObject impactVfx;
    [Min(0f)] public float impactVfxDuration = 0.8f;
    [Tooltip("After emission stops, longest time the impact may keep fading before it is cleared.")]
    [Min(0f)] public float impactVfxFadeTime = 0.5f;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Warns when the attack phase is too short for every staggered column to land.</summary>
    private void OnValidate()
    {
        var lastStrike = (Mathf.Min(strikeCount, columnCount) - 1) * staggerDelay;
        if (attackDuration < lastStrike)
            Debug.LogWarning($"{name}: attackDuration ({attackDuration}s) is shorter than the last column's " +
                             $"landing time ({lastStrike}s); late columns will never land.", this);
    }

    /// <summary>Runtime of the Shadow Columns attack.</summary>
    private sealed class Run : BossAttackRun
    {
        /// <summary>A column that has not landed yet, with its warning during the attack phase.</summary>
        private struct PendingStrike
        {
            public ArenaRegion Region;
            public float Time;
            public BossTelegraph Warning;
        }

        private readonly ShadowColumnsAttackData data;
        private readonly List<int> picked = new();
        private readonly List<ArenaRegion> regions = new();
        private readonly List<PendingStrike> pending = new();
        private float elapsed;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, ShadowColumnsAttackData data) : base(context) => this.data = data;

        /// <summary>Picks the columns (in landing order) and warns about all of them.</summary>
        public override void BeginTelegraph()
        {
            RandomPick.Distinct(data.columnCount, data.strikeCount, picked);
            regions.Clear();
            foreach (var index in picked)
            {
                ArenaLayout.Column(Context.ArenaCenter, Context.ArenaSize, index, data.columnCount,
                    data.columnWidth, out var center, out var size);
                var region = new ArenaRegion(center, size);
                regions.Add(region);
                Context.ShowTelegraph(region, data.telegraphDuration, data.telegraphOverride);
            }
        }

        /// <summary>Schedules every column; later ones keep a warning that blinks until they land.</summary>
        public override void BeginAttack()
        {
            pending.Clear();
            elapsed = 0f;
            for (var i = 0; i < regions.Count; i++)
            {
                var time = i * data.staggerDelay;
                pending.Add(new PendingStrike
                {
                    Region = regions[i],
                    Time = time,
                    // The telegraph-phase warnings were just cleared, so re-mark columns that land later.
                    Warning = time > 0f ? Context.ShowTelegraph(regions[i], time, data.telegraphOverride) : null,
                });
            }
            TickAttack(0f); // lands the first column (time 0) this frame
        }

        /// <summary>Lands each column when its time comes.</summary>
        public override void TickAttack(float deltaTime)
        {
            elapsed += deltaTime;
            var struck = false;
            for (var i = pending.Count - 1; i >= 0; i--)
            {
                if (elapsed < pending[i].Time)
                    continue;
                Strike(pending[i]);
                pending.RemoveAt(i);
                struck = true;
            }
            if (struck)
                Context.PlaySfx(data.impactSfx);
        }

        /// <summary>Draws the chosen columns in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.magenta;
            foreach (var region in regions)
                region.DrawGizmo();
        }

        /// <summary>Removes the column's warning, spawns the column and plays the impact.</summary>
        private void Strike(PendingStrike strike)
        {
            if (strike.Warning != null && strike.Warning.gameObject.activeSelf)
                Context.Pool.Despawn(strike.Warning);
            if (data.column != null)
                Context.FireHazardInRegion(data.column, strike.Region);
            var ground = new Vector3(strike.Region.Center.x, strike.Region.Bottom, strike.Region.Center.z);
            TimedVfx.Spawn(data.impactVfx, ground, Quaternion.identity, data.impactVfxDuration, null,
                data.impactVfxFadeTime);
        }
    }
}
