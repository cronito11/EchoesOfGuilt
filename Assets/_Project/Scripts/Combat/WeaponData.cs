/*
 * Program:        Echoes of Guilt
 * File:           WeaponData.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-01
 * Description:    ScriptableObject describing the player's weapon (normal and charged attacks).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin  Add attack
 */
using UnityEngine;

/// <summary>Data asset for a weapon with a normal attack and a charged attack.</summary>
[CreateAssetMenu(menuName = "Game/Combat/Weapon")]
public class WeaponData : ScriptableObject
{
    public ProjectileAttackData normalAttack;
    public ProjectileAttackData chargedAttack;
    public float chargeThreshold = 0.5f;
}
