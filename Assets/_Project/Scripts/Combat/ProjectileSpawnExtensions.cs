using UnityEngine;

public static class ProjectileSpawnExtensions
{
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
