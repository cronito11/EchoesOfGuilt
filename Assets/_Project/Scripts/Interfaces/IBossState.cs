/*
 * Program:        Echoes of Guilt
 * File:           IBossState.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-07
 * Description:    Interface for a single state in the boss finite state machine.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin     Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 */
/// <summary>One state of the boss state machine (idle, telegraph, attack, recover, ...).</summary>
public interface IBossState
{
    /// <summary>Called once when the state machine switches into this state.</summary>
    void Enter();
    /// <summary>Called every frame while this state is active.</summary>
    void Tick(float deltaTime);
    /// <summary>Called once when the state machine leaves this state.</summary>
    void Exit();
}
