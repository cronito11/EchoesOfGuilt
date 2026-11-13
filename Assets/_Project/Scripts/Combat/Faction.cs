/*
 * Program:        Echoes of Guilt
 * File:           Faction.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-01
 * Description:    Faction enum (Player/Enemy/Neutral) and the rule that decides who can damage whom.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin  Add attack
 */
/// <summary>Team an actor belongs to; used to stop friendly fire.</summary>
public enum Faction
{
    Player,
    Enemy,
    Neutral
}

/// <summary>Helper rules for comparing factions.</summary>
public static class FactionRules
{
    /// <summary>Checks whether an attacker may damage a target.</summary>
    public static bool IsHostile(Faction attacker, Faction target)
    {
        return attacker != target;
    }
}
