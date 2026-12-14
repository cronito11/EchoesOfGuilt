/*
 * Program:        Echoes of Guilt
 * File:           ObjectPoolManager.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Pool manager that keeps one UnityEngine.Pool.ObjectPool per prefab.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin     Add attack
 *   2026-11-18  Yu-Hsuan Chen  Activate pooled objects at their spawn position
 *   2026-11-19  Yu-Hsuan Chen  Add Level2 Boss model and animations, block input when play intro, and eye move forward when awaking
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
// External code: VContainer (hadashiA, MIT) is used so pooled instances get their dependencies injected on creation.
using VContainer;
using VContainer.Unity;

/// <summary>Keeps one ObjectPool per prefab and remembers which pool each instance belongs to.</summary>
public sealed class ObjectPoolManager : MonoBehaviour, IObjectPoolService
{
    private readonly Dictionary<Component, ObjectPool<Component>> pools = new();
    private readonly Dictionary<Component, ObjectPool<Component>> instancePools = new();
    private IObjectResolver resolver;

    // VContainer calls this method after the component is created, giving it the DI container.
    /// <summary>Receives the DI container used to instantiate pooled objects.</summary>
    [Inject]
    public void Construct(IObjectResolver resolver)
    {
        this.resolver = resolver;
    }

    /// <summary>Takes an instance of the prefab from its pool, creating the pool on first use.</summary>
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

        // Move first, then activate: an object activated at its old position (or the prefab's saved one) keeps
        // that pose in its Rigidbody, and interpolation would draw it, and its triggers would sit, in the wrong place.
        var instance = pool.Get();
        instance.transform.SetPositionAndRotation(position, rotation);
        instance.gameObject.SetActive(true);
        if (instance.TryGetComponent(out Rigidbody body))
        {
            body.position = position;
            body.rotation = rotation;
        }

        foreach (var poolable in instance.GetComponentsInChildren<IPoolable>(true))
            poolable.OnSpawned();
        return (T)instance;
    }

    /// <summary>Returns an instance to its pool; unknown objects are destroyed with a warning.</summary>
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

    /// <summary>Creates a new pool for a prefab.</summary>
    private ObjectPool<Component> CreatePool(Component prefab)
    {
        var poolCallbacks = new PoolCallbacks(this, prefab);
        return poolCallbacks.Pool;
    }

    /// <summary>Holds the callbacks for one prefab's pool, so each pool knows which prefab it creates.</summary>
    private sealed class PoolCallbacks
    {
        private readonly ObjectPoolManager manager;
        private readonly Component prefab;

        public ObjectPool<Component> Pool { get; }

        /// <summary>Builds the pool and wires up the create/get/release callbacks.</summary>
        public PoolCallbacks(ObjectPoolManager manager, Component prefab)
        {
            this.manager = manager;
            this.prefab = prefab;
            Pool = new ObjectPool<Component>(Create, OnGet, OnRelease);
        }

        /// <summary>Creates a new instance through VContainer so its [Inject] methods run.</summary>
        private Component Create()
        {
            // resolver.Instantiate (VContainer) = Instantiate + dependency injection
            var instance = manager.resolver.Instantiate(prefab, manager.transform);
            manager.instancePools.Add(instance, Pool);
            return instance;
        }

        /// <summary>Re-parents the instance; Spawn positions and activates it afterwards.</summary>
        private void OnGet(Component instance)
        {
            instance.transform.SetParent(manager.transform);
        }

        /// <summary>Notifies IPoolable components and deactivates the instance.</summary>
        private void OnRelease(Component instance)
        {
            foreach (var poolable in instance.GetComponentsInChildren<IPoolable>(true))
                poolable.OnDespawned();

            instance.gameObject.SetActive(false);
        }
    }
}
