/*
 * Program:        Echoes of Guilt
 * File:           PillPickup.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-10-31
 * Description:    Pill pickup that heals the player at the cost of some sanity.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 */
using UnityEngine;

/// <summary>Pill: restores health but drains some sanity (a risk/reward choice for the player).</summary>
public class PillPickup : PickupBase
{
    [SerializeField] private float healAmount = 20f;
    [SerializeField] private float sanityCost = 10f;

    /// <summary>Heals the player and drains sanity.</summary>
    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"PillPickup collected. Heal: {healAmount}, Sanity Cost: {sanityCost}");
        context.Health?.Heal(healAmount);
        context.Sanity?.DrainSanity(sanityCost);
    }
}
