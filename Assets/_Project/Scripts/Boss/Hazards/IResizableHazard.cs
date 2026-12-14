/*
 * Program:        Echoes of Guilt
 * File:           IResizableHazard.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Contract for hazards that fit their hitbox and visuals to an arena region.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add shared hazard sizing for Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
using UnityEngine;

/// <summary>A hazard that can resize its hitbox and visuals to match a telegraphed region.</summary>
public interface IResizableHazard
{
    /// <summary>Fits the hazard to a region of this size (X = width, Y = height, Z = depth).</summary>
    void SetSize(Vector3 size);
}
