/*
 * Program:        Echoes of Guilt
 * File:           IFadeOutHandler.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    Lets a pooled object react while it fades out before returning to the pool.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-19  Chiayi Lin     Fade attacks out on player death, boss death and phase change
 */

/// <summary>Lets a component react while PooledFadeOut fades its object out (e.g. stop dealing damage).</summary>
public interface IFadeOutHandler
{
    /// <summary>Called once when the fade starts: stop hurting and moving, but stay active.</summary>
    void BeginFadeOut();

    /// <summary>Called every tick while fading, with progress from 0 to 1.</summary>
    void TickFadeOut(float progress);
}
