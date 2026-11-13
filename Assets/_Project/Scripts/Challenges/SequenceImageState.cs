/*
 * Program:        Echoes of Guilt
 * File:           SequenceImageState.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    States of a symbol in the sequence mini-game.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
/// <summary>Progress state of a sequence symbol.</summary>
public enum SequenceImageState
{
    Pending,
    Current,
    Completed
}
