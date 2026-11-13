/*
 * Program:        Echoes of Guilt
 * File:           IDamageable.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-10
 * Description:    Interface for anything that can receive damage (player, boss).
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-11-01  Chiayi Lin                  Add attack
 *   2026-11-10  Yu-Hsuan Chen               Add Level1Boss telegraph and attack vfx
 */
/// <summary>Implemented by objects that projectiles and hazards can damage.</summary>
public interface IDamageable
{
    Faction Faction { get; }
    bool IsInvulnerable { get; }
    /// <summary>Applies damage to this object.</summary>
    void TakeDamage(float amount);
}
