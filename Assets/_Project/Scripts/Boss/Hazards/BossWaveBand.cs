using UnityEngine;

public sealed class BossWaveBand : MonoBehaviour, IPoolable
{
    [SerializeField] private CapsuleCollider hitbox;
    [Tooltip("Parent particle system; playing it plays every child layer.")]
    [SerializeField] private ParticleSystem rootFx;
    [Tooltip("Particle layers that use an Edge shape spanning the wave's height.")]
    [SerializeField] private ParticleSystem[] edgeEmitters;
    [Tooltip("Hitbox thickness along the travel direction.")]
    [SerializeField, Min(0.05f)] private float thickness = 0.6f;
    [Tooltip("Height the emission rates were tuned for; taller waves emit proportionally more.")]
    [SerializeField, Min(0.1f)] private float referenceHeight = 2f;

    private float[] baseRates;
    private int[] baseMaxParticles;
    private bool pendingPlay;

    private void Awake() => CacheBaseValues();

    public void SetHeight(float height)
    {
        height = Mathf.Max(0.1f, height);

        if (hitbox != null)
        {
            hitbox.direction = 1; // Y axis
            hitbox.radius = thickness * 0.5f;
            hitbox.height = Mathf.Max(height, thickness);
        }

        if (edgeEmitters == null)
            return;

        CacheBaseValues();
        var densityScale = height / referenceHeight;
        for (var i = 0; i < edgeEmitters.Length; i++)
        {
            var emitter = edgeEmitters[i];
            if (emitter == null)
                continue;
            var shape = emitter.shape;
            shape.radius = height * 0.5f;
            var emission = emitter.emission;
            emission.rateOverTimeMultiplier = baseRates[i] * densityScale;
            var main = emitter.main;
            main.maxParticles = Mathf.CeilToInt(baseMaxParticles[i] * Mathf.Max(1f, densityScale));
        }
    }

    public void OnSpawned()
    {
        if (rootFx == null)
            return;
        rootFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        pendingPlay = true;
    }

    public void OnDespawned()
    {
        pendingPlay = false;
        if (rootFx != null)
            rootFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void LateUpdate()
    {
        if (!pendingPlay)
            return;
        pendingPlay = false;
        rootFx.Play(true);
    }

    private void CacheBaseValues()
    {
        if (baseRates != null || edgeEmitters == null)
            return;
        baseRates = new float[edgeEmitters.Length];
        baseMaxParticles = new int[edgeEmitters.Length];
        for (var i = 0; i < edgeEmitters.Length; i++)
        {
            if (edgeEmitters[i] == null)
                continue;
            baseRates[i] = edgeEmitters[i].emission.rateOverTimeMultiplier;
            baseMaxParticles[i] = edgeEmitters[i].main.maxParticles;
        }
    }
}
