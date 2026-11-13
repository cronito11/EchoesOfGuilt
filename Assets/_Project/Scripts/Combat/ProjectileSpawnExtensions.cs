/*
 * Program:        Echoes of Guilt
 * File:           ProjectileSpawnExtensions.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-01
 * Description:    Extension method for spawning and launching a projectile from the pool.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin  Add attack
 */
using UnityEngine;

/// <summary>Helper extensions for firing projectiles through the object pool.</summary>
public static class ProjectileSpawnExtensions
{
    /// <summary>Spawns a projectile from the pool and launches it.</summary>
    public static ProjectileBase FireProjectile(
        this IObjectPoolService pool,
        ProjectileAttackData data,
        Vector3 position,
        Quaternion rotation,
        Faction caster)
    {
        if (data == null || data.prefab == null)
            throw new System.ArgumentException("Projectile attack data must reference a projectile prefab.", nameof(data));

        var projectile = pool.Spawn(data.prefab, position, rotation);
        projectile.Launch(data, caster);
        return projectile;
    }
}
