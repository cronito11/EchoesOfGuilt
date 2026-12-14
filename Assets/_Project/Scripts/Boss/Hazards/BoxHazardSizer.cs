/*
 * Program:        Echoes of Guilt
 * File:           BoxHazardSizer.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-18
 * Description:    Resizes a box-shaped hazard's collider and visual to fit an arena region.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add shared hazard sizing for Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 *   2026-11-18  Chiayi Lin     Add charging VFX and Boss2 GraspingShadows and RestrictingChains VFX
 */
using UnityEngine;

/// <summary>Fits a box hazard to a region without scaling the root, so child effects keep their scale.</summary>
public sealed class BoxHazardSizer : MonoBehaviour, IResizableHazard
{
    [Tooltip("Hitbox to resize. Found on this object if empty.")]
    [SerializeField] private BoxCollider hitbox;
    [Tooltip("Hitbox depth along Z. Regions are flat, so this is set here instead of from the region.")]
    [SerializeField, Min(0.01f)] private float hitboxDepth = 1f;
    [Tooltip("Optional child stretched to the region (e.g. a quad or sprite).")]
    [SerializeField] private Transform visual;
    [Tooltip("Size of the visual at scale 1 (a Unity quad is 1 x 1).")]
    [SerializeField] private Vector2 visualBaseSize = Vector2.one;

    [Header("Child Particle Effects")]
    [Tooltip("Resize every child particle system with a Box shape (e.g. vfx_MeteorRain_02) to the region's width.")]
    [SerializeField] private bool fitParticleEmitters = true;
    [Tooltip("Depth (Z) of the resized box emitters, so the effect stays in the 2.5D play plane.")]
    [SerializeField, Min(0.01f)] private float particleEmitterDepth = 1f;
    [Tooltip("Scale each emitter's rate with its new width, so narrow and wide hazards look equally dense.")]
    [SerializeField] private bool scaleParticleRateToWidth = true;
    [Tooltip("Extra multiplier on the emission rate after width scaling (1 = same density as the original effect).")]
    [SerializeField, Min(0f)] private float particleDensity = 1f;
    [Tooltip("Lowest emission rate after width scaling, so narrow hazards still show enough particles.")]
    [SerializeField, Min(0f)] private float particleMinRate = 10f;
    [Tooltip("Particles emitted immediately per unit of width when the hazard spawns, so it is never empty.")]
    [SerializeField, Min(0f)] private float particleBurstPerUnit = 1f;
    [Tooltip("Child particles collide only with a flat plane at the bottom of the hazard (the arena floor), so " +
             "scene props such as beds or walls can never swallow them. Off = collide with the layers below.")]
    [SerializeField] private bool useFloorPlane = true;
    [Tooltip("Moves the floor plane up (+) or down (-) from the bottom of the hazard.")]
    [SerializeField] private float floorPlaneOffset = 0f;
    [Tooltip("Used only when Use Floor Plane is off: layers the child particles collide with. " +
             "Nothing = keep each effect's own setting.")]
    [SerializeField] private LayerMask particleCollisionMask = 1 << 8; // layer 8 = Ground

    private Transform floorPlane;
    private ParticleSystem[] boxEmitters;
    private float[] baseEmitterWidths;
    private float[] baseEmitterRates;

    /// <summary>Finds the hitbox if it was not assigned and records the child emitters' original size and rate.</summary>
    private void Awake()
    {
        if (hitbox == null)
            hitbox = GetComponent<BoxCollider>();
        CacheBoxEmitters();
    }

    /// <summary>Resizes the hitbox and stretches the visual to the region; the visual keeps its Z scale.</summary>
    public void SetSize(Vector3 size)
    {
        if (hitbox != null)
        {
            hitbox.center = Vector3.zero; // the hazard is spawned at the region's centre
            hitbox.size = new Vector3(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y), hitboxDepth);
        }

        if (floorPlane != null)
            floorPlane.localPosition = new Vector3(0f, -size.y * 0.5f + floorPlaneOffset, 0f);

        FitBoxEmitters(size.x);

        if (visual == null)
            return;
        var scale = visual.localScale;
        scale.x = size.x / Mathf.Max(0.0001f, visualBaseSize.x);
        scale.y = size.y / Mathf.Max(0.0001f, visualBaseSize.y);
        visual.localScale = scale;
    }

    /// <summary>Stores every child box emitter with its original width and rate (pooled reuse sets absolute values).</summary>
    private void CacheBoxEmitters()
    {
        var all = GetComponentsInChildren<ParticleSystem>(true);
        var found = new System.Collections.Generic.List<ParticleSystem>();
        foreach (var system in all)
        {
            // Automatic culling pauses a looping system whose bounds look off-screen; right after a pooled
            // respawn (no particles yet) that can leave it paused and empty, so always simulate.
            var main = system.main;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var collision = system.collision;
            if (collision.enabled)
            {
                if (useFloorPlane)
                {
                    collision.type = ParticleSystemCollisionType.Planes;
                    collision.SetPlane(0, GetOrCreateFloorPlane());
                }
                else if (particleCollisionMask.value != 0)
                {
                    collision.collidesWith = particleCollisionMask;
                }
            }

            var shape = system.shape;
            if (shape.enabled && shape.shapeType == ParticleSystemShapeType.Box)
                found.Add(system);
        }

        boxEmitters = found.ToArray();
        baseEmitterWidths = new float[boxEmitters.Length];
        baseEmitterRates = new float[boxEmitters.Length];
        for (var i = 0; i < boxEmitters.Length; i++)
        {
            baseEmitterWidths[i] = boxEmitters[i].shape.scale.x;
            baseEmitterRates[i] = boxEmitters[i].emission.rateOverTimeMultiplier;
        }
    }

    /// <summary>Creates the child whose up axis is the collision plane; SetSize moves it to the hazard's bottom.</summary>
    private Transform GetOrCreateFloorPlane()
    {
        if (floorPlane != null)
            return floorPlane;

        floorPlane = new GameObject("ParticleFloorPlane").transform;
        floorPlane.SetParent(transform, false);
        floorPlane.localRotation = Quaternion.identity; // plane normal = up
        return floorPlane;
    }

    /// <summary>Stretches the child box emitters to the region width and clears anything emitted at the old size.</summary>
    private void FitBoxEmitters(float width)
    {
        if (!fitParticleEmitters || boxEmitters == null)
            return;

        width = Mathf.Max(0.01f, width);
        for (var i = 0; i < boxEmitters.Length; i++)
        {
            var system = boxEmitters[i];
            if (system == null)
                continue;

            var shape = system.shape;
            shape.scale = new Vector3(width, shape.scale.y, particleEmitterDepth);

            if (scaleParticleRateToWidth && baseEmitterWidths[i] > 0f)
            {
                var emission = system.emission;
                var rate = baseEmitterRates[i] * width / baseEmitterWidths[i] * particleDensity;
                emission.rateOverTimeMultiplier = Mathf.Max(particleMinRate, rate);
            }

            system.Clear(false);
            var burst = Mathf.CeilToInt(width * particleBurstPerUnit);
            if (burst > 0)
                system.Emit(burst);
        }
    }
}
