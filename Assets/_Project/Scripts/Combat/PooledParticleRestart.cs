/*
 * Program:        Echoes of Guilt
 * File:           PooledParticleRestart.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-10
 * Description:    Restarts a pooled particle effect cleanly each time it is reused.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 */
using UnityEngine;

/// <summary>Clears and replays a pooled particle effect so old particles never show.</summary>
public sealed class PooledParticleRestart : MonoBehaviour, IPoolable
{
    [SerializeField] private ParticleSystem rootFx;

    // Play is delayed to LateUpdate so the new spawn position is applied first.
    private bool pendingPlay;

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

    /// <summary>Plays the particles one frame step after spawning, at the correct position.</summary>
    private void LateUpdate()
    {
        if (!pendingPlay)
            return;
        pendingPlay = false;
        rootFx.Play(true);
    }
}
