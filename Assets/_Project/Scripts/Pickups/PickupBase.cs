using System;
using UnityEngine;

public abstract class PickupBase : MonoBehaviour, IPickup, IFrameTick
{
    //TODO: add pickup sound and vfx

    [SerializeField] private float lifetime = 0f; // 0 = never expires

    private bool collected;
    private float age;
    private Action<PickupBase> releaseToPool;

    internal void BindPool(Action<PickupBase> release)
        => releaseToPool = release;

    public void OnSpawned()
    {
        collected = false;
        age = 0f;
    }

    public bool Collect(PickupContext context)
    {
        if (collected)
            return false;

        collected = true;
        OnCollect(context);

        // TODO: play collectSfx and collectVfx

        Despawn();
        return true;
    }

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

    protected abstract void OnCollect(PickupContext context);

    protected virtual void Despawn()
    {
        if (releaseToPool != null)
            releaseToPool(this);
        else
            Destroy(gameObject);
    }
}
