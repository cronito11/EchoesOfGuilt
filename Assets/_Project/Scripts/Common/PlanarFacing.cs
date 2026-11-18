/*
 * Program:        Echoes of Guilt
 * File:           PlanarFacing.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-17
 * Description:    Helpers for turning an object to face a direction on the 2D (XY) gameplay plane.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 */
using UnityEngine;

/// <summary>
/// Turns objects on the XY plane so that their local +X (transform.right) points along a direction.
/// Only rotation around Z is kept, which matches how projectiles and sensors read "forward".
/// </summary>
public static class PlanarFacing
{
    private const float MinSqrLength = 0.000001f;

    /// <summary>Angle in degrees of a direction on the XY plane (0 = right, 90 = up).</summary>
    public static float AngleOf(Vector3 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

    /// <summary>
    /// Turns <paramref name="target"/> toward <paramref name="direction"/> at most
    /// <paramref name="degreesPerSecond"/> (0 or less = turn instantly). Does nothing for a zero direction.
    /// </summary>
    public static void RotateTowards(Transform target, Vector3 direction, float degreesPerSecond, float deltaTime)
    {
        if (target == null || ((Vector2)direction).sqrMagnitude < MinSqrLength)
            return;
        var goal = Quaternion.Euler(0f, 0f, AngleOf(direction));
        target.rotation = degreesPerSecond <= 0f
            ? goal
            : Quaternion.RotateTowards(target.rotation, goal, degreesPerSecond * deltaTime);
    }
}
