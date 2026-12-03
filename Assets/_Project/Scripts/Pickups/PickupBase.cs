/*
 * Program:        Echoes of Guilt
 * File:           PickupBase.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-02
 * Description:    Base class for pooled pickups: lifetime, collection and returning to the pool.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-06  Yu-Hsuan Chen  Add Level1Scene and use ObjectPool for pickup
 *   2026-12-02  Siying Li      Pickup sounds
 */
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager and the object pool.
using VContainer;

/// <summary>Base class for pickups: optional lifetime, one-time collection and pooling.</summary>
public abstract class PickupBase : MonoBehaviour, IPickup, IFrameTick, IPoolable
{
    //TODO: add pickup vfx

    [SerializeField] private float lifetime = 0f; // 0 = never expires
    [SerializeField] private AudioClip collectSfx;

    public AudioClip CollectSfx => collectSfx;

    private bool collected;
    private float age;
    private TimeManager timeManager;
    private IObjectPoolService pool;

    // VContainer calls this when the pool creates the pickup.
    /// <summary>Receives the services this pickup needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool)
    {
        this.timeManager = timeManager;
        this.pool = pool;
    }

    /// <summary>Resets state and starts ticking when taken from the pool.</summary>
    public void OnSpawned()
    {
        collected = false;
        age = 0f;
        timeManager.RegisterFrame(this);
    }

    /// <summary>Stops ticking when returned to the pool.</summary>
    public void OnDespawned()
    {
        timeManager.UnregisterFrame(this);
    }

    /// <summary>Collects the pickup once and applies its effect.</summary>
    public bool Collect(PickupContext context)
    {
        if (collected)
            return false;

        collected = true;
        OnCollect(context);

        // TODO: play collectVfx

        Despawn();
        return true;
    }

    /// <summary>Ages the pickup and despawns it when its lifetime ends.</summary>
    public void Tick(float deltaTime)
    {
        if (collected || lifetime <= 0f)
            return;

        age += deltaTime;
        if (age >= lifetime)
        {
            collected = true;
            Despawn();
        }
    }

    /// <summary>Applies the pickup-specific effect.</summary>
    protected abstract void OnCollect(PickupContext context);

    /// <summary>Returns the pickup to the pool, or destroys it if it was not pooled.</summary>
    protected virtual void Despawn()
    {
        if (pool != null)
            pool.Despawn(this);
        else
            Destroy(gameObject);
    }
}
