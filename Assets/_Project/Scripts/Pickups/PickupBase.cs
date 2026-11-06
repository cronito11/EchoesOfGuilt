using UnityEngine;
using VContainer;

public abstract class PickupBase : MonoBehaviour, IPickup, IFrameTick, IPoolable
{
    //TODO: add pickup sound and vfx

    [SerializeField] private float lifetime = 0f; // 0 = never expires

    private bool collected;
    private float age;
    private TimeManager timeManager;
    private IObjectPoolService pool;

    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool)
    {
        this.timeManager = timeManager;
        this.pool = pool;
    }

    public void OnSpawned()
    {
        collected = false;
        age = 0f;
        timeManager.RegisterFrame(this);
    }

    public void OnDespawned()
    {
        timeManager.UnregisterFrame(this);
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
        if (pool != null)
            pool.Despawn(this);
        else
            Destroy(gameObject);
    }
}
