/*
 * Program:        Echoes of Guilt
 * File:           BoxHazardSizer.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Resizes a box-shaped hazard's collider and visual to fit an arena region.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add shared hazard sizing for Level2 boss attacks
 */
using UnityEngine;

/// <summary>
/// Fits a box hazard (chains, shadow columns, floor shadows) to a region without scaling the root,
/// so the Rigidbody and child effects keep their own scale.
/// </summary>
public sealed class BoxHazardSizer : MonoBehaviour, IResizableHazard
{
    [Tooltip("Hitbox to resize. Found on this object if empty.")]
    [SerializeField] private BoxCollider hitbox;
    [Tooltip("Hitbox depth along Z. Regions are flat, so this is set here instead of from the region.")]
    [SerializeField, Min(0.01f)] private float hitboxDepth = 1f;
    [Tooltip("Optional child stretched to the region (e.g. a quad or sprite).")]
    [SerializeField] private Transform visual;
    [Tooltip("Size of the visual at scale 1 (a Unity quad is 1 x 1).")]
    [SerializeField] private Vector2 visualBaseSize = Vector2.one;

    /// <summary>Finds the hitbox if it was not assigned.</summary>
    private void Awake()
    {
        if (hitbox == null)
            hitbox = GetComponent<BoxCollider>();
    }

    /// <summary>Resizes the hitbox and stretches the visual to the region; the visual keeps its Z scale.</summary>
    public void SetSize(Vector3 size)
    {
        if (hitbox != null)
        {
            hitbox.center = Vector3.zero; // the hazard is spawned at the region's centre
            hitbox.size = new Vector3(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y), hitboxDepth);
        }

        if (visual == null)
            return;
        var scale = visual.localScale;
        scale.x = size.x / Mathf.Max(0.0001f, visualBaseSize.x);
        scale.y = size.y / Mathf.Max(0.0001f, visualBaseSize.y);
        visual.localScale = scale;
    }
}
