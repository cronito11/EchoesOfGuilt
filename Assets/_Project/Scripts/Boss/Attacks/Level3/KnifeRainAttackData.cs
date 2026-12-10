/*
 * Program:        Echoes of Guilt
 * File:           KnifeRainAttackData.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-09
 * Description:    Level3 boss attack: knives appear across the sky pointing down, then fall through platforms to
 *                 the floor.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-22  Siying Li  Add knife rain attack
 *   2026-12-04  Siying Li  Impact sound, also when a knife hits the player
 *   2026-12-09  Siying Li  Knives fall through platforms and land on the floor
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Knife Rain": knives appear spread across the top of the arena, each pointing down with a warning line to the
/// floor below it. They do not track the player. They fall through platforms and stop on the floor, so hiding
/// under a platform does not protect the player.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level3/Knife Rain")]
public sealed class KnifeRainAttackData : BossAttackData
{
    [Tooltip("Falling knife (LinearProjectile). It flies along its +X axis.")]
    public ProjectileAttackData knife;
    [Tooltip("Knife model shown in the sky before it falls (e.g. Knife.fbx). It gets the knife prefab's scale.")]
    public Transform knifeDisplay;
    [Tooltip("Optional hazard left where each knife lands (e.g. StationaryProjectile + BoxHazardSizer).")]
    public ProjectileAttackData landing;
    [Min(1)] public int knifeCount = 10;
    [Tooltip("How far below the top of the arena the knives appear.")]
    [Min(0f)] public float topMargin = 0.5f;
    [Tooltip("Space kept free at the left and right edges of the arena.")]
    [Min(0f)] public float edgeMargin = 0.5f;
    [Tooltip("Random sideways shift of each knife, so the spacing is not perfectly even.")]
    [Min(0f)] public float randomOffset = 0.2f;
    [Tooltip("Layers of the floor and platforms. Knives fall through every hit but the lowest (the floor) and " +
             "stop there. The arena's bottom edge is used if nothing is hit.")]
    public LayerMask surfaceMask;
    [Tooltip("Distance from the knife's pivot to its tip; the knife stops this far above the surface it hits.")]
    [Min(0f)] public float tipLength = 0.5f;
    [Tooltip("Thickness of each warning line.")]
    [Min(0.01f)] public float lineWidth = 0.12f;
    [Tooltip("Seconds between two knives falling. 0 = all at once.")]
    [Min(0f)] public float dropStagger;
    [Tooltip("One-shot effect where each knife lands.")]
    public GameObject impactVfx;
    [Min(0f)] public float impactVfxDuration = 0.8f;
    [Tooltip("After emission stops, longest time the impact may keep fading before it is cleared.")]
    [Min(0f)] public float impactVfxFadeTime = 0.5f;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Fills in the defaults for a new knife rain asset.</summary>
    private void Reset()
    {
        attackName = "Knife Rain";
        telegraphDuration = 2f;
        attackDuration = 2f;
        animationIndex = 2;
        surfaceMask = LayerMask.GetMask("Ground");
    }

    /// <summary>Warns when the attack ends before every knife falls, or the display is a projectile.</summary>
    private void OnValidate()
    {
        var lastDrop = (knifeCount - 1) * dropStagger;
        if (attackDuration < lastDrop)
            Debug.LogWarning($"{name}: attackDuration ({attackDuration}s) is shorter than the last knife's drop " +
                             $"time ({lastDrop}s); late knives will be left in the sky.", this);
        if (KnifePath.IsProjectile(knifeDisplay))
            Debug.LogWarning($"{name}: Knife Display is a projectile prefab, so the knives remove themselves at " +
                             "once. Use a plain model such as Knife.fbx.", this);
    }

    /// <summary>Runtime of the Knife Rain attack.</summary>
    private sealed class Run : BossAttackRun
    {
        /// <summary>One knife: where it waits, where it lands and how far it has got.</summary>
        private sealed class Drop
        {
            public Vector3 Start;
            public Vector3 Surface;
            public Vector3 Stop;
            public Transform Held;
            public BossTelegraph Warning;
            public ProjectileBase Knife;
            public float DropTime;
            public float LandTime;
            public bool Dropped;
            public bool Landed;
            public bool Hit;
        }

        private readonly KnifeRainAttackData data;
        private readonly List<Drop> drops = new();
        private float elapsed;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, KnifeRainAttackData data) : base(context) => this.data = data;

        /// <summary>Spreads the knives across the sky and draws a line from each to the surface below it.</summary>
        public override void BeginTelegraph()
        {
            drops.Clear();
            var left = ArenaLayout.Left(Context.ArenaCenter, Context.ArenaSize) + data.edgeMargin;
            var right = ArenaLayout.Right(Context.ArenaCenter, Context.ArenaSize) - data.edgeMargin;
            var y = ArenaLayout.Top(Context.ArenaCenter, Context.ArenaSize) - data.topMargin;
            var down = KnifePath.Rotation(Vector3.down);
            for (var i = 0; i < data.knifeCount; i++)
            {
                var x = Mathf.Lerp(left, right, (i + 0.5f) / data.knifeCount)
                        + Random.Range(-data.randomOffset, data.randomOffset);
                var drop = new Drop { Start = new Vector3(x, y, Context.ArenaCenter.z) };
                drop.Surface = SurfaceBelow(drop.Start);
                drop.Stop = new Vector3(x, Mathf.Min(drop.Start.y, drop.Surface.y + data.tipLength), drop.Start.z);
                drop.Held = KnifePath.SpawnDisplay(Context, data.knifeDisplay, data.knife, drop.Start, down);
                KnifePath.ShowLine(Context, drop.Start, drop.Surface, data.lineWidth, data.telegraphDuration,
                    data.telegraphOverride);
                drops.Add(drop);
            }
        }

        /// <summary>Schedules the drops; knives that fall later keep their line until they go.</summary>
        public override void BeginAttack()
        {
            elapsed = 0f;
            for (var i = 0; i < drops.Count; i++)
            {
                var drop = drops[i];
                drop.DropTime = i * data.dropStagger;
                if (drop.DropTime <= 0f) continue;
                drop.Warning = KnifePath.ShowLine(Context, drop.Start, drop.Surface, data.lineWidth, drop.DropTime,
                    data.telegraphOverride);
                if (drop.Warning != null)
                    drop.Warning.Tick(drop.DropTime);
            }
            TickAttack(0f);
        }

        /// <summary>Drops each knife when its time comes and stops it on the floor below.</summary>
        public override void TickAttack(float deltaTime)
        {
            elapsed += deltaTime;
            var landed = false;
            foreach (var drop in drops)
            {
                if (!drop.Dropped && elapsed >= drop.DropTime)
                    Release(drop);
                if (drop.Dropped && !drop.Landed && elapsed >= drop.LandTime)
                {
                    Land(drop);
                    if (!drop.Hit)
                        landed = true;
                }
            }
            if (landed)
                Context.PlaySfx(data.impactSfx);
        }

        /// <summary>Draws each knife's fall in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            foreach (var drop in drops)
                Gizmos.DrawLine(drop.Start, drop.Surface);
        }

        /// <summary>Lowest surface below a position (the floor, past any platforms), or the arena's bottom edge.</summary>
        private Vector3 SurfaceBelow(Vector3 position)
        {
            var ground = ArenaLayout.Bottom(Context.ArenaCenter, Context.ArenaSize);
            var distance = Mathf.Max(0f, position.y - ground);
            var hits = Physics.RaycastAll(position, Vector3.down, distance, data.surfaceMask,
                QueryTriggerInteraction.Ignore);
            if (hits.Length == 0)
                return new Vector3(position.x, ground, position.z);
            var lowest = hits[0].point.y;
            foreach (var hit in hits)
                lowest = Mathf.Min(lowest, hit.point.y);
            return new Vector3(position.x, lowest, position.z);
        }

        /// <summary>Removes the line and the waiting knife, and drops a real knife straight down.</summary>
        private void Release(Drop drop)
        {
            drop.Dropped = true;
            drop.LandTime = elapsed;
            if (drop.Warning != null && drop.Warning.gameObject.activeSelf)
                Context.Pool.Despawn(drop.Warning);
            drop.Warning = null;
            if (drop.Held != null && drop.Held.gameObject.activeSelf)
                Context.DespawnHazard(drop.Held);
            drop.Held = null;

            if (data.knife == null) return;
            drop.Knife = Context.FireHazard(data.knife, drop.Start, KnifePath.Rotation(Vector3.down));
            if (drop.Knife != null)
                drop.Knife.HitTarget += _ =>
                {
                    drop.Hit = true;
                    Context.PlaySfx(data.impactSfx);
                };
            if (data.knife.speed > 0f)
                drop.LandTime += (drop.Start.y - drop.Stop.y) / data.knife.speed;
        }

        /// <summary>Removes a knife that reached its surface, then spawns the landing hazard and impact.</summary>
        private void Land(Drop drop)
        {
            drop.Landed = true;
            if (!drop.Hit && drop.Knife != null && drop.Knife.gameObject.activeSelf)
                Context.DespawnHazard(drop.Knife);
            if (data.landing != null)
                Context.FireHazard(data.landing, drop.Surface, Quaternion.identity);
            TimedVfx.Spawn(data.impactVfx, drop.Surface, Quaternion.identity, data.impactVfxDuration, null,
                data.impactVfxFadeTime);
        }
    }
}
