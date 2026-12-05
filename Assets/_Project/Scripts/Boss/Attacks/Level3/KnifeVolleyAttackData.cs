/*
 * Program:        Echoes of Guilt
 * File:           KnifeVolleyAttackData.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level3 boss attack: knives hover in front of the boss, then each one is marked and thrown in turn.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-22  Siying Li  Add knife volley attack
 *   2026-11-22  Siying Li  Keep knives on the play plane so they draw in front of their lines
 *   2026-12-04  Siying Li  Impact sound, also when a knife hits the player
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Knife Volley": several knives appear in front of the boss at different heights and aim at the player.
/// One at a time, a warning line blinks along a knife's path to the player and that knife is thrown.
/// </summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level3/Knife Volley")]
public sealed class KnifeVolleyAttackData : BossAttackData
{
    [Tooltip("Flying knife (LinearProjectile). It flies along its +X axis.")]
    public ProjectileAttackData knife;
    [Tooltip("Knife model shown hovering before it is thrown (e.g. Knife.fbx). It gets the knife prefab's scale.")]
    public Transform knifeDisplay;
    [Tooltip("Optional hazard left where each knife lands (e.g. StationaryProjectile + BoxHazardSizer).")]
    public ProjectileAttackData landing;
    [Min(1)] public int knifeCount = 5;
    [Tooltip("Lowest knife's position relative to the boss. X points toward the player.")]
    public Vector3 firstKnifeOffset = new(1.2f, 0.6f, 0f);
    [Tooltip("Height between two hovering knives.")]
    [Min(0f)] public float knifeSpacing = 0.6f;
    [Tooltip("Thickness of the warning line along each throw path.")]
    [Min(0.01f)] public float lineWidth = 0.15f;
    [Tooltip("Seconds each warning line blinks before its knife is thrown.")]
    [Min(0.05f)] public float lineBlinkTime = 0.4f;
    [Tooltip("Seconds after a throw before the next knife's warning line appears.")]
    [Min(0f)] public float throwGap = 0.2f;
    [Tooltip("One-shot effect where each knife lands.")]
    public GameObject impactVfx;
    [Min(0f)] public float impactVfxDuration = 0.8f;
    [Tooltip("After emission stops, longest time the impact may keep fading before it is cleared.")]
    [Min(0f)] public float impactVfxFadeTime = 0.5f;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Seconds the attack phase needs to throw every knife.</summary>
    private float ThrowTime => knifeCount * (lineBlinkTime + throwGap);

    /// <summary>Fills in the defaults for a new knife volley asset.</summary>
    private void Reset()
    {
        attackName = "Knife Volley";
        telegraphDuration = 1.5f;
        attackDuration = ThrowTime + 1.5f;
        animationIndex = 1;
    }

    /// <summary>Warns when the attack phase is too short, or the display knife is a projectile prefab.</summary>
    private void OnValidate()
    {
        if (attackDuration < ThrowTime)
            Debug.LogWarning($"{name}: attackDuration ({attackDuration}s) is shorter than the time needed to throw " +
                             $"every knife ({ThrowTime}s); the last knives will be left hovering.", this);
        if (KnifePath.IsProjectile(knifeDisplay))
            Debug.LogWarning($"{name}: Knife Display is a projectile prefab, so the hovering knives remove " +
                             "themselves at once. Use a plain model such as Knife.fbx.", this);
    }

    /// <summary>Runtime of the Knife Volley attack.</summary>
    private sealed class Run : BossAttackRun
    {
        /// <summary>A thrown knife, with where and when it hits the ground.</summary>
        private sealed class Flight
        {
            public ProjectileBase Knife;
            public Vector3 Point;
            public float Time;
            public bool Hit;
        }

        private readonly KnifeVolleyAttackData data;
        private readonly List<Transform> knives = new();
        private readonly List<Flight> flights = new();
        private BossTelegraph line;
        private Vector3 aimPoint;
        private int next;
        private float elapsed;
        private float nextLineTime;
        private bool lineShown;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, KnifeVolleyAttackData data) : base(context) => this.data = data;

        /// <summary>Spawns the hovering knives in front of the boss, highest first.</summary>
        public override void BeginTelegraph()
        {
            knives.Clear();
            if (data.knifeDisplay == null) return;

            var boss = Context.Health.transform.position;
            var side = Context.Player != null && Context.Player.position.x < boss.x ? -1f : 1f;
            for (var i = data.knifeCount - 1; i >= 0; i--)
            {
                var offset = data.firstKnifeOffset;
                var position = new Vector3(boss.x + offset.x * side, boss.y + offset.y + i * data.knifeSpacing,
                    Context.ArenaCenter.z + offset.z);
                var knife = KnifePath.SpawnDisplay(Context, data.knifeDisplay, data.knife, position,
                    Quaternion.identity);
                if (knife != null)
                    knives.Add(knife);
            }
            AimKnives();
        }

        /// <summary>Keeps the hovering knives aimed at the player.</summary>
        public override void TickTelegraph(float deltaTime) => AimKnives();

        /// <summary>Starts the throw sequence with the first knife.</summary>
        public override void BeginAttack()
        {
            flights.Clear();
            next = 0;
            elapsed = 0f;
            nextLineTime = 0f;
            lineShown = false;
            TickAttack(0f);
        }

        /// <summary>Marks and throws one knife at a time, and lands the knives already thrown.</summary>
        public override void TickAttack(float deltaTime)
        {
            elapsed += deltaTime;
            AimKnives();
            if (next < knives.Count)
            {
                if (!lineShown && elapsed >= nextLineTime)
                    MarkNext();
                else if (lineShown && elapsed >= nextLineTime + data.lineBlinkTime)
                    ThrowNext();
            }

            for (var i = flights.Count - 1; i >= 0; i--)
            {
                if (elapsed < flights[i].Time)
                    continue;
                Land(flights[i]);
                flights.RemoveAt(i);
            }
        }

        /// <summary>Draws the hovering knives in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.red;
            for (var i = next; i < knives.Count; i++)
                if (knives[i] != null)
                    Gizmos.DrawWireSphere(knives[i].position, 0.2f);
        }

        /// <summary>Points every knife still waiting at the player; the marked one keeps its path.</summary>
        private void AimKnives()
        {
            if (Context.Player == null) return;
            var first = lineShown ? next + 1 : next;
            for (var i = first; i < knives.Count; i++)
                if (knives[i] != null)
                    knives[i].rotation = KnifePath.Rotation(Context.Player.position - knives[i].position);
        }

        /// <summary>Locks the player's position and blinks a warning line along the next knife's path.</summary>
        private void MarkNext()
        {
            lineShown = true;
            var knife = knives[next];
            if (knife == null) return;

            aimPoint = Context.Player != null ? Context.Player.position : Context.ArenaCenter;
            aimPoint.z = Context.ArenaCenter.z;
            var end = LandingPoint(knife.position);
            knife.rotation = KnifePath.Rotation(end - knife.position);
            line = KnifePath.ShowLine(Context, knife.position, end, data.lineWidth, data.lineBlinkTime,
                data.telegraphOverride);
        }

        /// <summary>Removes the line and the hovering knife, and throws a real knife along the path.</summary>
        private void ThrowNext()
        {
            if (line != null && line.gameObject.activeSelf)
                Context.Pool.Despawn(line);
            line = null;
            lineShown = false;
            nextLineTime = elapsed + data.throwGap;

            var hovering = knives[next++];
            if (hovering == null) return;
            var origin = hovering.position;
            Context.DespawnHazard(hovering);

            var end = LandingPoint(origin);
            var direction = end - origin;
            var flight = new Flight { Point = end, Time = elapsed };
            if (data.knife != null && direction.sqrMagnitude > 0.0001f)
            {
                flight.Knife = Context.FireHazard(data.knife, origin, KnifePath.Rotation(direction));
                if (flight.Knife != null)
                    flight.Knife.HitTarget += _ =>
                    {
                        flight.Hit = true;
                        Context.PlaySfx(data.impactSfx);
                    };
                if (data.knife.speed > 0f)
                    flight.Time += direction.magnitude / data.knife.speed;
            }
            flights.Add(flight);
        }

        /// <summary>Removes a knife that reached the ground, then spawns the landing hazard and impact.</summary>
        private void Land(Flight flight)
        {
            if (!flight.Hit && flight.Knife != null && flight.Knife.gameObject.activeSelf)
                Context.DespawnHazard(flight.Knife);
            if (data.landing != null)
                Context.FireHazard(data.landing, flight.Point, Quaternion.identity);
            TimedVfx.Spawn(data.impactVfx, flight.Point, Quaternion.identity, data.impactVfxDuration, null,
                data.impactVfxFadeTime);
            if (!flight.Hit)
                Context.PlaySfx(data.impactSfx);
        }

        /// <summary>Where a knife thrown from the origin through the locked position hits the ground.</summary>
        private Vector3 LandingPoint(Vector3 origin)
            => KnifePath.LandingPoint(origin, aimPoint, ArenaLayout.Bottom(Context.ArenaCenter, Context.ArenaSize));
    }
}
