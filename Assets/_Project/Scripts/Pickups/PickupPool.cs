using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

public class PickupPool : MonoBehaviour
{
    [SerializeField] private int defaultCapacity = 10;
    [SerializeField] private int maxSize = 50;

    private readonly Dictionary<PickupBase, ObjectPool<PickupBase>> pools = new();

    private TimeManager timeManager;

    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    public PickupBase Get(PickupBase prefab, Vector3 position)
    {
        if (prefab == null)
            return null;

        if (!pools.TryGetValue(prefab, out var pool))
        {
            pool = CreatePool(prefab);
            pools.Add(prefab, pool);
        }

        var pickup = pool.Get();
        pickup.transform.position = position;
        return pickup;
    }

    private ObjectPool<PickupBase> CreatePool(PickupBase prefab)
    {
        ObjectPool<PickupBase> pool = null;
        pool = new ObjectPool<PickupBase>(
            createFunc: () =>
            {
                var pickup = Instantiate(prefab, transform);
                pickup.gameObject.SetActive(false);
                pickup.BindPool(p => pool.Release(p));
                return pickup;
            },
            actionOnGet: pickup =>
            {
                pickup.OnSpawned();
                pickup.gameObject.SetActive(true);
                timeManager.RegisterFrame(pickup);
            },
            actionOnRelease: pickup =>
            {
                timeManager.UnregisterFrame(pickup);
                pickup.gameObject.SetActive(false);
            },
            actionOnDestroy: pickup =>
            {
                if (pickup != null)
                    Destroy(pickup.gameObject);
            },
            collectionCheck: true,
            defaultCapacity: defaultCapacity,
            maxSize: maxSize);
        return pool;
    }

    private void OnDestroy()
    {
        foreach (var pool in pools.Values)
            pool.Clear();
        pools.Clear();
    }
}
