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

        public override void BeginTelegraph()
        {
            lane = Random.Range(0, Mathf.Max(1, data.laneCount));
            LaneRect(out var center, out var size);
            Context.ShowTelegraph(center, size, data.telegraphDuration, data.telegraphOverride);
        }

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

        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            LaneRect(out var center, out var size);
            Gizmos.DrawWireCube(center, size);
        }

        private void LaneRect(out Vector3 center, out Vector3 size)
        {
            var count = Mathf.Max(1, data.laneCount);
            var y = Context.ArenaCenter.y - Context.ArenaSize.y * 0.5f + Context.ArenaSize.y * (lane + 0.5f) / count;
            center = new Vector3(Context.ArenaCenter.x, y, Context.ArenaCenter.z);
            size = new Vector3(Context.ArenaSize.x, Context.ArenaSize.y / count, 0.1f);
        }
    }
}
