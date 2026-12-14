/*
 * Program:        Echoes of Guilt
 * File:           ProjectileBase.cs
 * Author:         Chiayi Lin
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Base class for pooled projectiles: movement tick, hit detection, damage and despawning.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin     Add attack
 *   2026-11-05  Chiayi Lin     Fix Projectile reuse bug
 *   2026-11-07  Chiayi Lin     Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-07  Yu-Hsuan Chen  Add RumourWave VFX for Level1Boss
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-10  Yu-Hsuan Chen  Fix vfx error and warning
 *   2026-11-16  Yu-Hsuan Chen  Add despawnWhenBlocked so hazards can pass through invulnerable targets
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 *   2026-11-18  Chiayi Lin     Add charging VFX and Boss2 GraspingShadows and RestrictingChains VFX
 *   2026-11-19  Chiayi Lin     Stop moving and hitting while fading out
 *   2026-12-04  Siying Li      Hit event so attacks can play an impact sound on hit
 */
using System;
using System.Collections.Generic;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - [Inject] gives each pooled projectile its TimeManager and pool.
using VContainer;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
/// <summary>Base class for pooled projectiles: lifetime, hits, damage and hit VFX; subclasses move it.</summary>
public abstract class ProjectileBase : MonoBehaviour, IPhysicsTick, IPoolable, IFadeOutHandler
{
    [SerializeField] private LayerMask obstacleMask;
    [Tooltip("Despawn when hitting an invulnerable target (e.g. bullets on the boss shield). Turn off for hazards " +
             "the player dodges through, such as the protective shield wall.")]
    [SerializeField] private bool despawnWhenBlocked = true;

    [Header("Hit Feedback")]
    [Tooltip("Optional one-shot effect spawned on whatever this projectile damages (e.g. a distortion burst).")]
    [SerializeField] private GameObject hitEffectPrefab;
    [Tooltip("Parent the effect to the hit target so it follows them.")]
    [SerializeField] private bool attachHitEffectToTarget = true;
    [Tooltip("Seconds the effect keeps emitting before fading out. 0 = use the effect's own duration.")]
    [SerializeField, Min(0f)] private float hitEffectLifetime;

    public float Damage { get; private set; }
    public float Speed { get; private set; }
    public float Lifetime { get; private set; }
    public int PenetrationCount { get; private set; }
    public float SanityDamage { get; private set; }
    public Faction CasterFaction { get; private set; }
    public event Action<IDamageable> HitTarget;

    private readonly HashSet<IDamageable> hitTargets = new();
    private TimeManager timeManager;
    private IObjectPoolService pool;
    protected Rigidbody body;
    private float remainingLife;
    private int hitCount;
    private bool isActive;

    // VContainer calls this method when the pool creates the projectile.
    /// <summary>Receives the services this projectile needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool)
    {
        this.timeManager = timeManager;
        this.pool = pool;
    }

    /// <summary>Copies attack stats and resets state for a new shot.</summary>
    public virtual void Launch(ProjectileAttackData data, Faction caster)
    {
        Damage = data.damage;
        Speed = data.speed;
        Lifetime = data.lifetime;
        PenetrationCount = Mathf.Max(0, data.penetrationCount);
        SanityDamage = Mathf.Max(0f, data.sanityDamage);
        CasterFaction = caster;
        remainingLife = Lifetime;
        hitCount = 0;
        hitTargets.Clear();
        body = GetComponent<Rigidbody>();
        body.position = transform.position;
        body.rotation = transform.rotation;
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        isActive = true;
    }

    /// <summary>Starts receiving physics ticks when taken from the pool.</summary>
    public void OnSpawned()
    {
        isActive = true;
        timeManager.RegisterPhysics(this);
    }

    /// <summary>Stops physics ticks and clears hit state when returned to the pool.</summary>
    public void OnDespawned()
    {
        timeManager.UnregisterPhysics(this);
        HitTarget = null;
        hitTargets.Clear();
        hitCount = 0;
        isActive = false;
    }

    /// <summary>Stops moving, hitting and counting lifetime; the fader returns it to the pool afterwards.</summary>
    public void BeginFadeOut()
    {
        isActive = false;
        if (body != null && !body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>Nothing to animate; the projectile's particles are faded by the fader.</summary>
    public void TickFadeOut(float progress) { }

    /// <summary>Counts down lifetime and moves the projectile.</summary>
    public void FixedTick(float fixedDeltaTime)
    {
        if (!isActive)
            return;

        remainingLife -= fixedDeltaTime;
        if (remainingLife <= 0f)
        {
            Despawn();
            return;
        }

        Move(fixedDeltaTime);
    }

    /// <summary>Moves the projectile for one physics step; implemented by subclasses.</summary>
    protected abstract void Move(float deltaTime);

    /// <summary>Despawns on obstacles, damages hostile targets, and despawns when penetration runs out.</summary>
    private void OnTriggerEnter(Collider other)
    {
        if (!isActive)
            return;

        if ((obstacleMask.value & (1 << other.gameObject.layer)) != 0)
        {
            Despawn();
            return;
        }

        var target = other.GetComponentInParent<IDamageable>();
        if (target == null || hitTargets.Contains(target) ||
            !FactionRules.IsHostile(CasterFaction, target.Faction))
            return;

        // Blocked (e.g. the boss behind its shield): no damage and no hit feedback. The projectile stops, unless
        // it is a dodge-through hazard. Trigger enter fires once, so a target that stays inside after its
        // invulnerability ends is not hit by this projectile: the dodge succeeded.
        if (target.IsInvulnerable)
        {
            if (despawnWhenBlocked)
                Despawn();
            return;
        }

        hitTargets.Add(target);
        target.TakeDamage(Damage);
        if (SanityDamage > 0f && target is ISanityModifiable sanityTarget)
            sanityTarget.DrainSanity(SanityDamage);
        SpawnHitEffect(other);
        OnHit(target, other);
        HitTarget?.Invoke(target);
        hitCount++;
        if (DespawnWhenPenetrationRunsOut && hitCount > PenetrationCount)
            Despawn();
    }

    // Area hazards override this so they last their whole lifetime (each target is still hit only once).
    protected virtual bool DespawnWhenPenetrationRunsOut => true;

    /// <summary>Hook for subclasses to add extra behaviour on a hit.</summary>
    protected virtual void OnHit(IDamageable target, Collider hitCollider)
    {
    }

    /// <summary>Spawns the optional hit effect on the target.</summary>
    private void SpawnHitEffect(Collider hitCollider)
    {
        if (hitEffectPrefab == null)
            return;

        // Hits are rare, so a plain Instantiate/Destroy is fine here instead of pooling.
        var parent = attachHitEffectToTarget ? hitCollider.transform : null;
        TimedVfx.Spawn(hitEffectPrefab, hitCollider.bounds.center, Quaternion.identity, hitEffectLifetime, parent);
    }

    /// <summary>Returns the projectile to the pool (only once).</summary>
    protected void Despawn()
    {
        if (!isActive)
            return;

        isActive = false;
        pool.Despawn(this);
    }
}
