/*
 * Program:        Echoes of Guilt
 * File:           HazardSizeExtensions.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Helper that resizes any spawned hazard to a region, with a scale fallback.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add shared hazard sizing for Level2 boss attacks
 */
using UnityEngine;

/// <summary>Extension methods for fitting spawned hazards to telegraphed regions.</summary>
public static class HazardSizeExtensions
{
    /// <summary>
    /// Fits the hazard to <paramref name="size"/>: uses its <see cref="IResizableHazard"/> if it has one,
    /// otherwise scales the whole object.
    /// </summary>
    public static void ApplySize(this Component hazard, Vector3 size)
    {
        if (hazard == null)
            return;
        if (hazard.TryGetComponent(out IResizableHazard resizable))
            resizable.SetSize(size);
        else
            hazard.transform.localScale = size;
    }
}
