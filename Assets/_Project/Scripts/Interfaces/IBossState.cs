/*
 * Program:        Echoes of Guilt
 * File:           IBossState.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Interface for a single state in the boss finite state machine.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin     Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-16  Yu-Hsuan Chen  Extend the shared IState contract
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
/// <summary>One state of the boss state machine (idle, telegraph, attack, recover and so on).</summary>
public interface IBossState : IState
{
}
