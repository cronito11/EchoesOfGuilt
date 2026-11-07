using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Boss/Attacks/Falling Fists")]
public sealed class FallingFistsAttackData : BossAttackData
{
    public ProjectileAttackData fist;
    [Min(1)] public int columnCount = 3;
    public float columnWidth = 1f;
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    private sealed class Run : BossAttackRun
    {
        private readonly FallingFistsAttackData data;
        private readonly List<int> columns = new();
        public Run(IBossContext context, FallingFistsAttackData data) : base(context) => this.data = data;
        public override void BeginTelegraph()
        {
            columns.Clear();
            var count = Mathf.Max(1, data.columnCount);
            columns.Add(Random.Range(0, count));
        }
        public override void BeginAttack()
        {
            if (data.fist == null) return;
            var count = Mathf.Max(1, data.columnCount);
            foreach (var column in columns)
            {
                var x = Context.ArenaCenter.x - Context.ArenaSize.x * 0.5f +
                    Context.ArenaSize.x * (column + 0.5f) / count;
                var position = new Vector3(x, Context.ArenaCenter.y + Context.ArenaSize.y * 0.5f, Context.ArenaCenter.z);
                Context.FireHazard(data.fist, position, Quaternion.FromToRotation(Vector3.right, Vector3.down));
            }
        }
        public override void DrawGizmos()
        {
            Gizmos.color = Color.yellow;
            var count = Mathf.Max(1, data.columnCount);
            foreach (var column in columns)
            {
                var x = Context.ArenaCenter.x - Context.ArenaSize.x * 0.5f +
                    Context.ArenaSize.x * (column + 0.5f) / count;
                Gizmos.DrawWireCube(new Vector3(x, Context.ArenaCenter.y, Context.ArenaCenter.z),
                    new Vector3(data.columnWidth, Context.ArenaSize.y, 0.1f));
            }
        }
    }
}
