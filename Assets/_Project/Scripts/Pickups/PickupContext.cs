/*
 * Program:        Echoes of Guilt
 * File:           PickupContext.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-10-31
 * Description:    Value type bundling the targets and services a pickup can affect.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 */
/// <summary>The things a pickup can affect, passed in when it is collected.</summary>
public readonly struct PickupContext
{
    public IHealable Health { get; }
    public ISanityModifiable Sanity { get; }
    public IScoreService Score { get; }

    /// <summary>Creates a pickup context.</summary>
    public PickupContext(IHealable health, ISanityModifiable sanity, IScoreService score)
    {
        Health = health;
        Sanity = sanity;
        Score = score;
    }
}
