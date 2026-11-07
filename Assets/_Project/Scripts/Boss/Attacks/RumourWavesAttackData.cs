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
