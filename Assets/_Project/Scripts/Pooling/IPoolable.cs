/*
 * Program:        Echoes of Guilt
 * File:           IPoolable.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-01
 * Description:    Interface for components that need to reset themselves when pooled.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin  Add attack
 */
/// <summary>Lets pooled objects reset state when taken from or returned to the pool.</summary>
public interface IPoolable
{
    /// <summary>Called right after the object is taken from the pool and activated.</summary>
    void OnSpawned();
    /// <summary>Called right before the object is returned to the pool and deactivated.</summary>
    void OnDespawned();
}
