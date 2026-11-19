/*
 * Program:        Echoes of Guilt
 * File:           ShieldWallHazard.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Full-height shield wall hazard with an optional gap, built from an upper and a lower hitbox.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Remove segment visuals; the wall is shown by a single VFX child
 */
using UnityEngine;

/// <summary>
/// Fits a moving shield wall's hitboxes to the arena height and optionally opens a gap in them.
/// Put both BoxColliders on the projectile's root (so ProjectileBase receives their triggers).
/// The wall's look comes from a single VFX child, which this component does not resize.
/// With no gap the upper hitbox covers the full height and the lower one is disabled.
/// </summary>
public sealed class ShieldWallHazard : MonoBehaviour, IResizableHazard
{
    private const float MinSegmentHeight = 0.05f;

    [SerializeField] private BoxCollider upperHitbox;
    [SerializeField] private BoxCollider lowerHitbox;
    [Tooltip("Wall thickness along the travel direction.")]
    [SerializeField, Min(0.05f)] private float thickness = 0.8f;
    [Tooltip("Hitbox depth along Z.")]
    [SerializeField, Min(0.01f)] private float depth = 1f;

    /// <summary>Fits the wall to a region's height with no gap.</summary>
    public void SetSize(Vector3 size) => Configure(size.y, 0f, 0f);

    /// <summary>
    /// Fits the wall to <paramref name="height"/> (centred on this object) with a gap of
    /// <paramref name="gapHeight"/> centred <paramref name="gapOffset"/> above the wall's centre. 0 = no gap.
    /// </summary>
    public void Configure(float height, float gapOffset, float gapHeight)
    {
        var half = Mathf.Max(MinSegmentHeight, height) * 0.5f;
        gapHeight = Mathf.Clamp(gapHeight, 0f, half * 2f);

        if (gapHeight <= 0f)
        {
            SetSegment(upperHitbox, -half, half);
            SetSegment(lowerHitbox, 0f, 0f); // disabled
            return;
        }

        var gapMin = Mathf.Clamp(gapOffset - gapHeight * 0.5f, -half, half);
        var gapMax = Mathf.Clamp(gapOffset + gapHeight * 0.5f, -half, half);
        SetSegment(upperHitbox, gapMax, half);
        SetSegment(lowerHitbox, -half, gapMin);
    }

    /// <summary>Places one hitbox between two local Y positions; disables it if it is too short.</summary>
    private void SetSegment(BoxCollider hitbox, float yMin, float yMax)
    {
        if (hitbox == null)
            return;
        var length = yMax - yMin;
        hitbox.enabled = length >= MinSegmentHeight;
        hitbox.center = new Vector3(0f, (yMin + yMax) * 0.5f, 0f);
        hitbox.size = new Vector3(thickness, Mathf.Max(MinSegmentHeight, length), depth);
    }
}
