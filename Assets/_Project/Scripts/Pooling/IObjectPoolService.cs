/*
 * Program:        Echoes of Guilt
 * File:           IObjectPoolService.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-01
 * Description:    Interface for the shared object pool service.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin  Add attack
 */
using UnityEngine;

/// <summary>Spawns and recycles pooled objects to avoid Instantiate/Destroy every frame.</summary>
public interface IObjectPoolService
{
    /// <summary>Gets an instance of a prefab from its pool (or creates one).</summary>
    T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component;
    /// <summary>Returns an instance to its pool.</summary>
    void Despawn(Component instance);
}
