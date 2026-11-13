/*
 * Program:        Echoes of Guilt
 * File:           ProjectileAttackData.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-07
 * Description:    ScriptableObject holding the settings of one projectile attack.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin  Add attack
 *   2026-11-07  Chiayi Lin  Add boss state machine
 */
using UnityEngine;

/// <summary>Data asset describing a projectile attack (prefab, damage, speed, lifetime...).</summary>
[CreateAssetMenu(menuName = "Game/Combat/Projectile Attack")]
public class ProjectileAttackData : ScriptableObject
{
    public ProjectileBase prefab;
    public float damage = 1f;
    public float speed = 10f;
    public float lifetime = 3f;
    public float cooldown = 0.2f;
    public int penetrationCount;
    public float sanityDamage;
}
