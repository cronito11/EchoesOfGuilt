using UnityEngine;

public interface IObjectPoolService
{
    T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component;
    void Despawn(Component instance);
}
