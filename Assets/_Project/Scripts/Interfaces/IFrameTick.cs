/*
 * Program:        Echoes of Guilt
 * File:           IFrameTick.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Interface for objects updated every frame by the central time manager.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
/// <summary>Receives a per-frame update from TimeManager instead of using Unity's Update().</summary>
public interface IFrameTick
{
    /// <summary>Per-frame update.</summary>
    void Tick(float deltaTime);
}
