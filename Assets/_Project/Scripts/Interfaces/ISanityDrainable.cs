/*
 * Program:        Echoes of Guilt
 * File:           ISanityDrainable.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Interface for anything whose sanity can be drained or recovered.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
/// <summary>Implemented by objects with a sanity value (the player).</summary>
public interface ISanityModifiable
{
    /// <summary>Lowers sanity.</summary>
    void DrainSanity(float amount);
    /// <summary>Raises sanity.</summary>
    void RecoverSanity(float amount);
}