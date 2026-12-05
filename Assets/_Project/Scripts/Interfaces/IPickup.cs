/*
 * Program:        Echoes of Guilt
 * File:           IPickup.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-02
 * Description:    Interface for collectible pickups.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-12-02  Siying Li      Pickup sounds
 */
using UnityEngine;

/// <summary>A collectible item that applies an effect when the player touches it.</summary>
public interface IPickup
{
    AudioClip CollectSfx { get; }

    /// <summary>Applies the pickup's effect.</summary>
    bool Collect(PickupContext context);
}
