using System.Collections.Generic;
using UnityEngine;
using VContainer;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public abstract class ProjectileBase : MonoBehaviour, IPhysicsTick, IPoolable
{
    [SerializeField] private LayerMask obstacleMask;

    [Header("Hit Feedback")]
    [Tooltip("Optional one-shot effect spawned on whatever this projectile damages (e.g. a distortion burst).")]
    [SerializeField] private GameObject hitEffectPrefab;
    [Tooltip("Parent the effect to the hit target so it follows them.")]
    [SerializeField] private bool attachHitEffectToTarget = true;
    [Tooltip("Seconds before the effect is destroyed. 0 = work it out from the effect's particle systems.")]
    [SerializeField, Min(0f)] private float hitEffectLifetime;

    public float Damage { get; private set; }
    public float Speed { get; private set; }
    public float Lifetime { get; private set; }
    public int PenetrationCount { get; private set; }
    public float SanityDamage { get; private set; }
    public Faction CasterFaction { get; private set; }

    private readonly HashSet<IDamageable> hitTargets = new();
    private TimeManager timeManager;
    private IObjectPoolService pool;
    protected Rigidbody body;
    private float remainingLife;
    private int hitCount;
    private bool isActive;

    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool)
    {
        this.timeManager = timeManager;
        this.pool = pool;
    }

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
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        isActive = true;
    }

    public void OnSpawned()
    {
        isActive = true;
        timeManager.RegisterPhysics(this);
    }

    public void OnDespawned()
    {
        timeManager.UnregisterPhysics(this);
        hitTargets.Clear();
        hitCount = 0;
        isActive = false;
    }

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

    protected abstract void Move(float deltaTime);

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

        hitTargets.Add(target);
        target.TakeDamage(Damage);
        if (SanityDamage > 0f && target is ISanityModifiable sanityTarget)
            sanityTarget.DrainSanity(SanityDamage);
        SpawnHitEffect(other);
        OnHit(target, other);
        hitCount++;
        if (hitCount > PenetrationCount)
            Despawn();
    }

    protected virtual void OnHit(IDamageable target, Collider hitCollider)
    {
    }

    private void SpawnHitEffect(Collider hitCollider)
    {
        if (hitEffectPrefab == null)
            return;

        // Hits are rare, so a plain Instantiate/Destroy is fine here instead of pooling.
        var parent = attachHitEffectToTarget ? hitCollider.transform : null;
        var effect = Instantiate(hitEffectPrefab, hitCollider.bounds.center, Quaternion.identity, parent);
        Destroy(effect, hitEffectLifetime > 0f ? hitEffectLifetime : EstimateEffectDuration(effect));
    }

    private static float EstimateEffectDuration(GameObject effect)
    {
        var longest = 0.5f;
        foreach (var system in effect.GetComponentsInChildren<ParticleSystem>())
        {
            var main = system.main;
            var duration = main.startDelay.constantMax + main.duration + main.startLifetime.constantMax;
            longest = Mathf.Max(longest, duration);
        }
        return longest;
    }

    protected void Despawn()
    {
        if (!isActive)
            return;

        isActive = false;
        pool.Despawn(this);
    }
}
