/*
 * Program:        Echoes of Guilt
 * File:           TimedVfx.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-10
 * Description:    Spawns a one-shot particle effect and destroys it after it finishes.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 */
using UnityEngine;

/// <summary>Self-destroying VFX: stops emitting after a set time, then destroys itself.</summary>
public sealed class TimedVfx : MonoBehaviour
{
    private const float LoopingFallbackDuration = 1f;
    private const float MaxLingerTime = 5f;

    private ParticleSystem[] systems;
    private float stopAt;
    private float destroyAt;
    private bool stopped;

    /// <summary>Instantiates an effect and attaches a TimedVfx to manage its lifetime.</summary>
    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float duration,
        Transform parent = null, float maxLinger = MaxLingerTime)
    {
        if (prefab == null)
            return null;

        var instance = Instantiate(prefab, position, rotation, parent);
        instance.AddComponent<TimedVfx>().Begin(duration, maxLinger);
        return instance;
    }

    /// <summary>Stores the particle systems and computes when to stop and when to destroy.</summary>
    private void Begin(float duration, float maxLinger)
    {
        systems = GetComponentsInChildren<ParticleSystem>();
        if (duration <= 0f)
            duration = EstimateEmitTime(systems);
        stopAt = Time.time + duration;
        destroyAt = stopAt + Mathf.Max(0f, maxLinger);
    }

    /// <summary>Stops emitting on time, then destroys the object once particles are gone.</summary>
    private void Update()
    {
        if (!stopped && Time.time >= stopAt)
        {
            stopped = true;
            foreach (var system in systems)
                if (system != null)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        if (stopped && (!AnyAlive() || Time.time >= destroyAt))
            Destroy(gameObject);
    }

    /// <summary>Checks whether any particle system still has live particles.</summary>
    private bool AnyAlive()
    {
        foreach (var system in systems)
            if (system != null && system.IsAlive(false))
                return true;
        return false;
    }

    /// <summary>Estimates how long the effect emits, based on start delay and duration.</summary>
    private static float EstimateEmitTime(ParticleSystem[] systems)
    {
        var longest = 0.1f;
        foreach (var system in systems)
        {
            var main = system.main;
            var emitTime = main.loop ? LoopingFallbackDuration : main.duration;
            longest = Mathf.Max(longest, main.startDelay.constantMax + emitTime);
        }
        return longest;
    }
}
