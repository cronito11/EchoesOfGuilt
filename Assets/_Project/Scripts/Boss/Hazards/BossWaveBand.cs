/*
 * Program:        Echoes of Guilt
 * File:           BossWaveBand.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Wave hazard that resizes its hitbox and particles to fit a lane height.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Add RumourWave VFX for Level1Boss
 *   2026-11-16  Yu-Hsuan Chen  Implement IResizableHazard
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
using UnityEngine;

/// <summary>Rumour wave hazard that resizes its hitbox and particles to the lane height.</summary>
public sealed class BossWaveBand : MonoBehaviour, IPoolable, IResizableHazard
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

    /// <summary>Saves the original emission values.</summary>
    private void Awake() => CacheBaseValues();

    /// <summary>Fits the wave to a lane; only the height matters because the wave travels along the lane.</summary>
    public void SetSize(Vector3 size) => SetHeight(size.y);

    /// <summary>Resizes the hitbox and particle emitters to the given height.</summary>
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
        // Taller waves emit more particles so the density looks the same.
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

    /// <summary>Clears old particles and schedules a fresh play.</summary>
    public void OnSpawned()
    {
        if (rootFx == null)
            return;
        rootFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        pendingPlay = true;
    }

    /// <summary>Stops and clears the particles when returned to the pool.</summary>
    public void OnDespawned()
    {
        pendingPlay = false;
        if (rootFx != null)
            rootFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>Plays the particles after the pool has moved the wave into position.</summary>
    private void LateUpdate()
    {
        if (!pendingPlay)
            return;
        pendingPlay = false;
        rootFx.Play(true);
    }

    /// <summary>Stores the original emission rate and max particles of each emitter (only once).</summary>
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
