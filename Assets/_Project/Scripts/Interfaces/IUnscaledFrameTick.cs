/*
 * Program:        Echoes of Guilt
 * File:           IUnscaledFrameTick.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Interface for objects updated every frame using unscaled (real) time.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
/// <summary>Per-frame update in real time; keeps running while the game is slowed or paused.</summary>
public interface IUnscaledFrameTick
{
    /// <summary>Per-frame update using real time.</summary>
    void UnscaledTick(float deltaTime);
}