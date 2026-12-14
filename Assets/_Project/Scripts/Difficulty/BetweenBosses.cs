/*
 * Program:        Echoes of Guilt
 * File:           BetweenBosses.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-03
 * Description:    How health and sanity carry into the next boss fight.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty rules
 *   2026-12-03  Chiayi Lin  Add difficulty effect
 */

/// <summary>What happens to health and sanity when moving on to the next boss.</summary>
public enum BetweenBosses
{
    /// <summary>Start the next fight with full health and sanity (Easy).</summary>
    FullRestore = 0,

    /// <summary>Recover part of both, capped at their maximum (Medium).</summary>
    PartialRecover = 1,

    /// <summary>Keep the remaining values (Hard).</summary>
    Carry = 2
}
