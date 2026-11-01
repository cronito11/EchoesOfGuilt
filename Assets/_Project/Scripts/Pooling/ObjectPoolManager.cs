using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;
using VContainer.Unity;

public sealed class ObjectPoolManager : MonoBehaviour, IObjectPoolService
{
    private readonly Dictionary<Component, ObjectPool<Component>> pools = new();
    private readonly Dictionary<Component, ObjectPool<Component>> instancePools = new();
    private IObjectResolver resolver;

    [Inject]
    public void Construct(IObjectResolver resolver)
    {
        this.resolver = resolver;
    }

    public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        if (prefab == null)
            throw new System.ArgumentNullException(nameof(prefab));
        if (resolver == null)
            throw new System.InvalidOperationException("ObjectPoolManager has not been injected.");

        if (!pools.TryGetValue(prefab, out var pool))
        {
            pool = CreatePool(prefab);
            pools.Add(prefab, pool);
        }

        var instance = pool.Get();
        instance.transform.SetPositionAndRotation(position, rotation);
        return (T)instance;
    }

    public void Despawn(Component instance)
    {
        if (instance == null)
            return;

        if (instancePools.TryGetValue(instance, out var pool))
        {
            pool.Release(instance);
            return;
        }

        Debug.LogWarning($"Cannot despawn pooled object '{instance.name}': it is not managed by this pool.");
        Destroy(instance.gameObject);
    }

    private ObjectPool<Component> CreatePool(Component prefab)
    {
        var poolCallbacks = new PoolCallbacks(this, prefab);
        return poolCallbacks.Pool;
    }

    private sealed class PoolCallbacks
    {
        private readonly ObjectPoolManager manager;
        private readonly Component prefab;

        public ObjectPool<Component> Pool { get; }

        public PoolCallbacks(ObjectPoolManager manager, Component prefab)
        {
            this.manager = manager;
            this.prefab = prefab;
            Pool = new ObjectPool<Component>(Create, OnGet, OnRelease);
        }

        private Component Create()
        {
            var instance = manager.resolver.Instantiate(prefab, manager.transform);
            manager.instancePools.Add(instance, Pool);
            return instance;
        }

        private void OnGet(Component instance)
        {
            instance.transform.SetParent(manager.transform);
            instance.gameObject.SetActive(true);

            foreach (var poolable in instance.GetComponentsInChildren<IPoolable>(true))
                poolable.OnSpawned();
        }

        private void OnRelease(Component instance)
        {
            foreach (var poolable in instance.GetComponentsInChildren<IPoolable>(true))
                poolable.OnDespawned();

            instance.gameObject.SetActive(false);
        }
    }
}
