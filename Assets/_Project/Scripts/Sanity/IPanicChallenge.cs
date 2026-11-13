/*
 * Program:        Echoes of Guilt
 * File:           IPanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Interface for a timed panic mini-game.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using System;

/// <summary>A timed mini-game shown during a panic attack.</summary>
public interface IPanicChallenge
{
    event Action<bool> OnCompleted;

    bool IsRunning { get; }
    float RemainingTime { get; }

    /// <summary>Sets the time limit before starting.</summary>
    void Configure(float duration);
    /// <summary>Starts the challenge.</summary>
    void Begin();
    /// <summary>Stops the challenge without raising OnCompleted.</summary>
    void Cancel();
}