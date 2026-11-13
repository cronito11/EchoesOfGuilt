/*
 * Program:        Echoes of Guilt
 * File:           DropOnDestroyed.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-06
 * Description:    Drops a random pickup from a drop table when this object is destroyed or Drop() is called.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-06  Yu-Hsuan Chen  Add Level1Scene and use ObjectPool for pickup
 */
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects the scene's PickupSpawner.
using VContainer;

/// <summary>Rolls a drop table and spawns the resulting pickup at this object's position.</summary>
public class DropOnDestroyed : MonoBehaviour
{
    [SerializeField] private DropTable table;

    private PickupSpawner spawner;

    // VContainer calls this after creation; TryResolve leaves spawner null if the scene has no PickupSpawner.
    /// <summary>Looks up the scene's pickup spawner.</summary>
    [Inject]
    public void Construct(IObjectResolver resolver)
    {
        resolver.TryResolve(out spawner);
    }

    /// <summary>Rolls the drop table and spawns the result (also in the context menu).</summary>
    [ContextMenu("Drop")]
    public void Drop()
    {
        if (spawner == null)
        {
            Debug.LogWarning($"{name}: no PickupSpawner. Check the scene has one and this object is in MainScope's Auto Inject Game Objects.", this);
            return;
        }
        spawner.SpawnFromTable(table, transform.position);
    }
}
