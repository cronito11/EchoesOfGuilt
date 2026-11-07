using UnityEngine;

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
