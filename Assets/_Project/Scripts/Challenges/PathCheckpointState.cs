/*
 * Program:        Echoes of Guilt
 * File:           PathCheckpointState.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    States of a path mini-game checkpoint.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
/// <summary>Progress state of a path checkpoint.</summary>
public enum PathCheckpointState
{
    Pending,
    Current,
    Completed
}
