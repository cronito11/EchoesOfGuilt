using UnityEngine;

[CreateAssetMenu(menuName = "Game/Boss/Attacks/Public Exposure")]
public sealed class PublicExposureAttackData : BossAttackData
{
    public ProjectileAttackData frame;
    public float trackDuration = 1.5f;
    [Tooltip("Size of the warning area; match it to the frame hazard's size.")]
    public Vector3 areaSize = Vector3.one;
    [Tooltip("Warning colour once the position stops tracking the player.")]
    public Color lockedColor = Color.white;
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    private sealed class Run : BossAttackRun
    {
        private readonly PublicExposureAttackData data;
        private Vector3 lockedPosition;
        private float elapsed;
        private bool locked;
        private BossTelegraph telegraph;
        public Run(IBossContext context, PublicExposureAttackData data) : base(context) => this.data = data;

        public override void BeginTelegraph()
        {
            lockedPosition = Context.Player != null ? Context.Player.position : Context.ArenaCenter;
            telegraph = Context.ShowTelegraph(lockedPosition, data.areaSize, data.telegraphDuration);
        }

        public override void TickTelegraph(float deltaTime)
        {
            elapsed += deltaTime;
            if (elapsed <= data.trackDuration)
            {
                if (Context.Player != null)
                    lockedPosition = Context.Player.position;
                if (telegraph != null)
                    telegraph.SetCenter(lockedPosition);
            }
            else if (!locked)
            {
                locked = true;
                if (telegraph != null)
                    telegraph.SetColor(data.lockedColor);
            }
        }

        public override void BeginAttack()
        {
            telegraph = null;
            if (data.frame == null) return;
            Context.FireHazard(data.frame, lockedPosition, Quaternion.identity);
        }

        public override void DrawGizmos()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(lockedPosition, data.areaSize);
        }
    }
}
