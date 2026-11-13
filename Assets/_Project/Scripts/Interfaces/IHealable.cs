/*
 * Program:        Echoes of Guilt
 * File:           IHealable.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Interface for anything whose health can be restored.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
/// <summary>Implemented by objects that can be healed (e.g. by a pill pickup).</summary>
public interface IHealable
{
    /// <summary>Restores health.</summary>
    void Heal(float amount);
}