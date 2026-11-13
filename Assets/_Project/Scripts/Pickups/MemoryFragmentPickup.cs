/*
 * Program:        Echoes of Guilt
 * File:           MemoryFragmentPickup.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-01
 * Description:    Collectible memory fragment that awards fragment score.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-01  Siying Li      Add Scoring
 */
using UnityEngine;

/// <summary>Story collectible; awards fragment points (each fragment ID is scored once).</summary>
public class MemoryFragmentPickup : PickupBase
{
    [SerializeField] private string fragmentId;

    // TODO: only interactable on Medium/Hard difficulty
    // TODO: can be destroyed by boss hazards
    /// <summary>Awards fragment score.</summary>
    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"MemoryFragmentPickup collected. Fragment ID: {fragmentId}");
        context.Score?.AddFragmentScore(fragmentId);

        // TODO: notify diary/narrative system with fragmentId
    }
}
