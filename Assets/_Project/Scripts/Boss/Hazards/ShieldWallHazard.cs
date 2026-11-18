/*
 * Program:        Echoes of Guilt
 * File:           ShieldWallHazard.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Full-height shield wall hazard with an optional gap, built from an upper and a lower segment.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 */
using UnityEngine;

/// <summary>
/// Fits a moving shield wall to the arena height and optionally opens a gap in it.
/// Put both BoxColliders on the projectile's root (so ProjectileBase receives their triggers) and the
/// visuals on children. With no gap the upper segment covers the full height and the lower one is hidden.
/// </summary>
public sealed class ShieldWallHazard : MonoBehaviour, IResizableHazard
{
    private const float MinSegmentHeight = 0.05f;

    [SerializeField] private BoxCollider upperHitbox;
    [SerializeField] private BoxCollider lowerHitbox;
    [Tooltip("Optional child stretched over the upper segment (e.g. a quad).")]
    [SerializeField] private Transform upperVisual;
    [Tooltip("Optional child stretched over the lower segment.")]
    [SerializeField] private Transform lowerVisual;
    [Tooltip("Wall thickness along the travel direction.")]
    [SerializeField, Min(0.05f)] private float thickness = 0.8f;
    [Tooltip("Hitbox depth along Z.")]
    [SerializeField, Min(0.01f)] private float depth = 1f;
    [Tooltip("Size of each visual at scale 1 (a Unity quad is 1 x 1).")]
    [SerializeField] private Vector2 visualBaseSize = Vector2.one;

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
            SetSegment(upperHitbox, upperVisual, -half, half);
            SetSegment(lowerHitbox, lowerVisual, 0f, 0f); // hidden
            return;
        }

        var gapMin = Mathf.Clamp(gapOffset - gapHeight * 0.5f, -half, half);
        var gapMax = Mathf.Clamp(gapOffset + gapHeight * 0.5f, -half, half);
        SetSegment(upperHitbox, upperVisual, gapMax, half);
        SetSegment(lowerHitbox, lowerVisual, -half, gapMin);
    }

    /// <summary>Places one segment between two local Y positions; hides it if it is too short.</summary>
    private void SetSegment(BoxCollider hitbox, Transform visual, float yMin, float yMax)
    {
        var length = yMax - yMin;
        var visible = length >= MinSegmentHeight;
        var mid = (yMin + yMax) * 0.5f;

        if (hitbox != null)
        {
            hitbox.enabled = visible;
            hitbox.center = new Vector3(0f, mid, 0f);
            hitbox.size = new Vector3(thickness, Mathf.Max(MinSegmentHeight, length), depth);
        }

        if (visual == null)
            return;
        visual.gameObject.SetActive(visible);
        if (!visible)
            return;
        var position = visual.localPosition;
        visual.localPosition = new Vector3(position.x, mid, position.z);
        var scale = visual.localScale;
        scale.x = thickness / Mathf.Max(0.0001f, visualBaseSize.x);
        scale.y = length / Mathf.Max(0.0001f, visualBaseSize.y);
        visual.localScale = scale;
    }
}
