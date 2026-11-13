/*
 * Program:        Echoes of Guilt
 * File:           CharacterStatsConfig.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-11-01
 * Description:    ScriptableObject holding the player's base stats and input action references.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-11-01  Ernest Kukurudziak          testing
 *   2026-11-01  Ernest Kukurudziak          jump
 */
using UnityEngine;

/// <summary>Data asset with the player's base stats and input bindings.</summary>
[CreateAssetMenu(menuName = "Game/Character Stats")]
public class CharacterStatsConfig : ScriptableObject
{
    public Stats BaseStats;
    public InputActions InputActions;
}

