/*
 * Program:        Echoes of Guilt
 * File:           IState.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Generic state contract shared by every finite state machine (boss, sentinel, ...).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Extract shared state machine for Level2 boss and eye sentinel
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
/// <summary>One state of a finite state machine.</summary>
public interface IState
{
    /// <summary>Called once when the state machine switches into this state.</summary>
    void Enter();
    /// <summary>Called every frame while this state is active.</summary>
    void Tick(float deltaTime);
    /// <summary>Called once when the state machine leaves this state.</summary>
    void Exit();
}
