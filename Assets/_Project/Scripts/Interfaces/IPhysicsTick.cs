/*
 * Program:        Echoes of Guilt
 * File:           IPhysicsTick.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Interface for objects updated on the fixed physics step by the time manager.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
/// <summary>Receives a fixed-timestep update from TimeManager instead of using FixedUpdate().</summary>
public interface IPhysicsTick
{
    /// <summary>Fixed physics update.</summary>
    void FixedTick(float fixedDeltaTime);
}