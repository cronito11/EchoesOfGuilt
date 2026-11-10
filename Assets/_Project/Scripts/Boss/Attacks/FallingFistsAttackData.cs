using System.Collections.Generic;
using UnityEngine;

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
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    private sealed class Run : BossAttackRun
    {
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
        public Run(IBossContext context, FallingFistsAttackData data) : base(context) => this.data = data;

        public override void BeginTelegraph()
        {
            columns.Clear();
            columns.Add(Random.Range(0, Mathf.Max(1, data.columnCount)));
            foreach (var column in columns)
            {
                ColumnRect(column, out var center, out var size);
                Context.ShowTelegraph(center, size, data.telegraphDuration, data.telegraphOverride);
            }
        }

        public override void BeginAttack()
        {
            pending.Clear();
            elapsed = 0f;
            if (data.fist == null) return;

            var top = Context.ArenaCenter.y + Context.ArenaSize.y * 0.5f;
            var ground = Context.ArenaCenter.y - Context.ArenaSize.y * 0.5f;
            foreach (var column in columns)
            {
                ColumnRect(column, out var center, out _);
                var position = new Vector3(center.x, top, Context.ArenaCenter.z);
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

        public override void TickAttack(float deltaTime)
        {
            elapsed += deltaTime;
            for (var i = pending.Count - 1; i >= 0; i--)
            {
                var impact = pending[i];
                if (elapsed < impact.Time)
                    continue;
                TimedVfx.Spawn(data.impactVfx, impact.Point, Quaternion.identity, data.impactVfxDuration, null, data.impactVfxFadeTime);
                Context.DespawnHazard(impact.Hazard); // stop it falling through the floor
                pending.RemoveAt(i);
            }
        }

        public override void DrawGizmos()
        {
            Gizmos.color = Color.yellow;
            foreach (var column in columns)
            {
                ColumnRect(column, out var center, out var size);
                Gizmos.DrawWireCube(center, size);
            }
        }

        private void ColumnRect(int column, out Vector3 center, out Vector3 size)
        {
            var count = Mathf.Max(1, data.columnCount);
            var x = Context.ArenaCenter.x - Context.ArenaSize.x * 0.5f + Context.ArenaSize.x * (column + 0.5f) / count;
            center = new Vector3(x, Context.ArenaCenter.y, Context.ArenaCenter.z);
            size = new Vector3(data.columnWidth, Context.ArenaSize.y, 0.1f);
        }
    }
}
