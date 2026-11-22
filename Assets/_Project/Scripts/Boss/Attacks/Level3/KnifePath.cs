/*
 * Program:        Echoes of Guilt
 * File:           KnifePath.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-22
 * Description:    Shared helpers for the Level3 knife attacks: throw path, knife rotation and warning line.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-22  Siying Li  Add knife volley attack
 *   2026-11-22  Siying Li  Move an existing warning line so it can follow the player
 */
using UnityEngine;

/// <summary>Path and warning helpers shared by the knife attacks.</summary>
public static class KnifePath
{
    /// <summary>Where a knife thrown from the origin through the aim point hits the ground.</summary>
    public static Vector3 LandingPoint(Vector3 origin, Vector3 aim, float groundY)
    {
        var direction = aim - origin;
        if (direction.y >= -0.0001f)
            return aim;
        var t = (groundY - origin.y) / direction.y;
        return origin + direction * Mathf.Max(1f, t);
    }

    /// <summary>Rotation that points a knife's +X along a direction with its edge facing down.</summary>
    public static Quaternion Rotation(Vector3 direction)
    {
        var rotation = Quaternion.FromToRotation(Vector3.right, direction);
        if (direction.x < 0f)
            rotation *= Quaternion.Euler(180f, 0f, 0f);
        return rotation;
    }

    /// <summary>Spawns a hovering display knife, sized like the thrown knife's prefab.</summary>
    public static Transform SpawnDisplay(IBossContext context, Transform display, ProjectileAttackData knife,
        Vector3 position, Quaternion rotation)
    {
        if (display == null) return null;
        var instance = context.SpawnHazard(display, position, rotation);
        if (instance != null && knife != null && knife.prefab != null)
            instance.localScale = knife.prefab.transform.localScale;
        return instance;
    }

    /// <summary>True if a display knife is a projectile prefab, which removes itself as soon as it spawns.</summary>
    public static bool IsProjectile(Transform display)
        => display != null && display.GetComponentInChildren<ProjectileBase>(true) != null;

    /// <summary>Shows a warning stretched and rotated along the line from start to end.</summary>
    public static BossTelegraph ShowLine(IBossContext context, Vector3 start, Vector3 end, float width, float duration,
        BossTelegraph prefab)
    {
        var line = context.ShowTelegraph((start + end) * 0.5f, Vector3.one, duration, prefab);
        PlaceLine(line, start, end, width);
        return line;
    }

    /// <summary>Moves, stretches and rotates a warning so it runs from start to end.</summary>
    public static void PlaceLine(BossTelegraph line, Vector3 start, Vector3 end, float width)
    {
        if (line == null) return;
        var path = end - start;
        line.SetCenter((start + end) * 0.5f);
        line.transform.localScale = new Vector3(new Vector2(path.x, path.y).magnitude, width, 1f);
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
    }
}
