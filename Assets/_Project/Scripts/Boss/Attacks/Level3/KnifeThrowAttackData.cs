/*
 * Program:        Echoes of Guilt
 * File:           KnifeThrowAttackData.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level3 boss attack: a knife appears and a warning line marks its path, then the knife is thrown.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-22  Siying Li  Add knife throw attack
 *   2026-11-22  Siying Li  Use shared KnifePath helpers
 *   2026-11-22  Siying Li  Show the knife in front of the boss before it is thrown
 *   2026-11-22  Siying Li  Knife and line follow the player, then lock. knife drawn in front of the line
 *   2026-12-04  Siying Li  Impact sound, also when a knife hits the player
 */
using UnityEngine;

/// <summary>
/// "Knife Throw": a knife appears in front of the boss and a warning line runs from it through the player's
/// position to the ground, then the boss plays its throw animation and the knife flies along that line.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level3/Knife Throw")]
public sealed class KnifeThrowAttackData : BossAttackData
{
    [Tooltip("Flying knife (LinearProjectile). It flies along its +X axis.")]
    public ProjectileAttackData knife;
    [Tooltip("Knife model shown in front of the boss until it is thrown (e.g. Knife.fbx). It gets the knife " +
             "prefab's scale.")]
    public Transform knifeDisplay;
    [Tooltip("Optional hazard left where the knife lands (e.g. StationaryProjectile + BoxHazardSizer).")]
    public ProjectileAttackData landing;
    [Tooltip("Thickness of the warning line along the throw path.")]
    [Min(0.01f)] public float lineWidth = 0.15f;
    [Tooltip("Where the warning line starts along the throw path, measured from the knife. Negative values " +
             "start it behind the knife so the line covers the whole blade.")]
    public float lineStartDistance = -0.2f;
    [Tooltip("Where the knife appears and leaves from, relative to the boss. X points toward the player.")]
    public Vector3 throwOffset = new(0f, 1.5f, 0f);
    [Tooltip("Seconds of the warning that the knife and its line follow the player before locking in.")]
    [Min(0f)] public float trackDuration = 1.5f;
    [Tooltip("Seconds into the throw animation before the knife is released.")]
    [Min(0f)] public float releaseDelay = 0.6f;
    [Tooltip("One-shot effect where the knife lands.")]
    public GameObject impactVfx;
    [Min(0f)] public float impactVfxDuration = 0.8f;
    [Tooltip("After emission stops, longest time the impact may keep fading before it is cleared.")]
    [Min(0f)] public float impactVfxFadeTime = 0.5f;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Fills in the defaults for a new knife throw asset.</summary>
    private void Reset()
    {
        attackName = "Knife Throw";
        telegraphDuration = 2f;
        attackDuration = 2f;
        animationIndex = 0;
    }

    /// <summary>Warns when the attack ends before the knife is released, or the display is a projectile.</summary>
    private void OnValidate()
    {
        if (attackDuration < releaseDelay)
            Debug.LogWarning($"{name}: attackDuration ({attackDuration}s) is shorter than releaseDelay " +
                             $"({releaseDelay}s); the knife will never be thrown.", this);
        if (KnifePath.IsProjectile(knifeDisplay))
            Debug.LogWarning($"{name}: Knife Display is a projectile prefab, so the knife removes itself at once. " +
                             "Use a plain model such as Knife.fbx.", this);
    }

    /// <summary>Runtime of the Knife Throw attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly KnifeThrowAttackData data;
        private Vector3 aimPoint;
        private Vector3 landPoint;
        private BossTelegraph warning;
        private Transform heldKnife;
        private ProjectileBase thrownKnife;
        private float side = 1f;
        private float telegraphElapsed;
        private float elapsed;
        private float landTime;
        private bool thrown;
        private bool landed;
        private bool knifeHit;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, KnifeThrowAttackData data) : base(context) => this.data = data;

        /// <summary>Shows the knife in front of the boss and draws its path to the player.</summary>
        public override void BeginTelegraph()
        {
            telegraphElapsed = 0f;
            aimPoint = PlayerPoint();
            side = aimPoint.x < Context.Health.transform.position.x ? -1f : 1f;
            var origin = ThrowOrigin();
            heldKnife = KnifePath.SpawnDisplay(Context, data.knifeDisplay, data.knife, origin,
                KnifePath.Rotation(LandingPoint(origin) - origin));
            warning = ShowLine(data.telegraphDuration);
        }

        /// <summary>Turns the knife and its line to follow the player until the aim locks.</summary>
        public override void TickTelegraph(float deltaTime)
        {
            telegraphElapsed += deltaTime;
            if (telegraphElapsed > data.trackDuration) return;

            aimPoint = PlayerPoint();
            var origin = ThrowOrigin();
            var end = LandingPoint(origin);
            if (heldKnife != null)
                heldKnife.rotation = KnifePath.Rotation(end - origin);
            KnifePath.PlaceLine(warning, LineStart(origin, end), end, data.lineWidth);
        }

        /// <summary>Keeps the path marked at full strength until the knife is released.</summary>
        public override void BeginAttack()
        {
            elapsed = 0f;
            thrown = false;
            landed = false;
            knifeHit = false;
            thrownKnife = null;
            warning = ShowLine(data.releaseDelay);
            if (warning != null)
                warning.Tick(data.releaseDelay);
        }

        /// <summary>Releases the knife after the wind-up, then lands it at the end of the path.</summary>
        public override void TickAttack(float deltaTime)
        {
            elapsed += deltaTime;
            if (!thrown && elapsed >= data.releaseDelay)
                Throw();
            if (thrown && !landed && elapsed >= landTime)
                Land();
        }

        /// <summary>Draws the throw path in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(ThrowOrigin(), LandingPoint(ThrowOrigin()));
        }

        /// <summary>Shows a warning along the throw path, starting a little in front of the boss.</summary>
        private BossTelegraph ShowLine(float duration)
        {
            var origin = ThrowOrigin();
            var end = LandingPoint(origin);
            return KnifePath.ShowLine(Context, LineStart(origin, end), end, data.lineWidth, duration,
                data.telegraphOverride);
        }

        /// <summary>Where the warning line starts: Line Start Distance along the path from the knife.</summary>
        private Vector3 LineStart(Vector3 origin, Vector3 end)
        {
            var path = end - origin;
            return origin + path.normalized * Mathf.Min(data.lineStartDistance, path.magnitude);
        }

        /// <summary>The player's position on the play plane (the arena's Z), or the arena centre.</summary>
        private Vector3 PlayerPoint()
        {
            var point = Context.Player != null ? Context.Player.position : Context.ArenaCenter;
            point.z = Context.ArenaCenter.z;
            return point;
        }

        /// <summary>Where the knife, thrown through the aimed player position, hits the ground.</summary>
        private Vector3 LandingPoint(Vector3 origin)
            => KnifePath.LandingPoint(origin, aimPoint, ArenaLayout.Bottom(Context.ArenaCenter, Context.ArenaSize));

        /// <summary>Gets the point the knife leaves from, on the play plane so it draws in front of its line.</summary>
        private Vector3 ThrowOrigin()
        {
            var boss = Context.Health.transform.position;
            return new Vector3(boss.x + data.throwOffset.x * side, boss.y + data.throwOffset.y,
                Context.ArenaCenter.z + data.throwOffset.z);
        }

        /// <summary>Removes the warning line and held knife, then throws a knife at the locked position.</summary>
        private void Throw()
        {
            thrown = true;
            landTime = elapsed;
            if (warning != null && warning.gameObject.activeSelf)
                Context.Pool.Despawn(warning);
            warning = null;
            if (heldKnife != null && heldKnife.gameObject.activeSelf)
                Context.DespawnHazard(heldKnife);
            heldKnife = null;
            var origin = ThrowOrigin();
            landPoint = LandingPoint(origin);
            if (data.knife == null) return;

            var direction = landPoint - origin;
            if (direction.sqrMagnitude < 0.0001f) return;
            thrownKnife = Context.FireHazard(data.knife, origin, KnifePath.Rotation(direction));
            if (thrownKnife != null)
                thrownKnife.HitTarget += _ =>
                {
                    knifeHit = true;
                    Context.PlaySfx(data.impactSfx);
                };
            if (data.knife.speed > 0f)
                landTime += direction.magnitude / data.knife.speed;
        }

        /// <summary>Removes the flying knife, then spawns the landing hazard and impact.</summary>
        private void Land()
        {
            landed = true;
            if (!knifeHit && thrownKnife != null && thrownKnife.gameObject.activeSelf)
                Context.DespawnHazard(thrownKnife);
            if (data.landing != null)
                Context.FireHazard(data.landing, landPoint, Quaternion.identity);
            TimedVfx.Spawn(data.impactVfx, landPoint, Quaternion.identity, data.impactVfxDuration, null,
                data.impactVfxFadeTime);
            if (!knifeHit)
                Context.PlaySfx(data.impactSfx);
        }
    }
}
