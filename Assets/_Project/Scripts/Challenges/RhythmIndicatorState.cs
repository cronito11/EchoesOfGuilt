/*
 * Program:        Echoes of Guilt
 * File:           RhythmIndicatorState.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    States of the rhythm mini-game indicator.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
/// <summary>Visual state of the rhythm indicator.</summary>
public enum RhythmIndicatorState
{
    Waiting,
    Ready,
    Hit,
    Miss,
    Complete
}
