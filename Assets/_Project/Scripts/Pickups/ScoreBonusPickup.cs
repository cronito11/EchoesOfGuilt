/*
 * Program:        Echoes of Guilt
 * File:           ScoreBonusPickup.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-01
 * Description:    Pickup that adds bonus points to the score.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-01  Siying Li      Add Scoring
 */
using UnityEngine;

/// <summary>Bonus pickup that adds a fixed number of points.</summary>
public class ScoreBonusPickup : PickupBase
{
    [SerializeField] private int points = 50;

    /// <summary>Adds the bonus points.</summary>
    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"ScoreBonusPickup collected. Points: {points}");
        context.Score?.AddScore(points);
    }
}
