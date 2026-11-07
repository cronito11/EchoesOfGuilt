using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Boss/Attacks/Rumour Waves")]
public sealed class RumourWavesAttackData : BossAttackData
{
    public ProjectileAttackData wave;
    [Min(1)] public int laneCount = 3;
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    private sealed class Run : BossAttackRun
    {
        private readonly RumourWavesAttackData data;
        private int lane;
        public Run(IBossContext context, RumourWavesAttackData data) : base(context) => this.data = data;
        public override void BeginTelegraph() => lane = Random.Range(0, Mathf.Max(1, data.laneCount));
        public override void BeginAttack()
        {
            if (data.wave == null) return;
            var y = Context.ArenaCenter.y - Context.ArenaSize.y * 0.5f +
                Context.ArenaSize.y * (lane + 0.5f) / Mathf.Max(1, data.laneCount);
            var position = new Vector3(Context.ArenaCenter.x - Context.ArenaSize.x * 0.5f, y, Context.ArenaCenter.z);
            Context.FireHazard(data.wave, position, Quaternion.identity);
        }
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            var y = Context.ArenaCenter.y - Context.ArenaSize.y * 0.5f +
                Context.ArenaSize.y * (lane + 0.5f) / Mathf.Max(1, data.laneCount);
            Gizmos.DrawWireCube(new Vector3(Context.ArenaCenter.x, y, Context.ArenaCenter.z),
                new Vector3(Context.ArenaSize.x, Context.ArenaSize.y / Mathf.Max(1, data.laneCount), 0.1f));
        }
    }
}

[CreateAssetMenu(menuName = "Game/Boss/Attacks/Public Exposure")]
public sealed class PublicExposureAttackData : BossAttackData
{
    public ProjectileAttackData frame;
    public float trackDuration = 1.5f;
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    private sealed class Run : BossAttackRun
    {
        private readonly PublicExposureAttackData data;
        private Vector3 lockedPosition;
        private float elapsed;
        public Run(IBossContext context, PublicExposureAttackData data) : base(context) => this.data = data;
        public override void BeginTelegraph() => lockedPosition = Context.Player != null ? Context.Player.position : Context.ArenaCenter;
        public override void TickTelegraph(float deltaTime)
        {
            elapsed += deltaTime;
            if (elapsed <= data.trackDuration && Context.Player != null)
                lockedPosition = Context.Player.position;
        }
        public override void BeginAttack()
        {
            if (data.frame == null) return;
            Context.FireHazard(data.frame, lockedPosition, Quaternion.identity);
        }
        public override void DrawGizmos()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(lockedPosition, Vector3.one);
        }
    }
}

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
