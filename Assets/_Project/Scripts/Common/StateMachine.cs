/*
 * Program:        Echoes of Guilt
 * File:           StateMachine.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Plain C# state machine that applies queued state changes at the start of the next tick.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Extract shared state machine for Level2 boss and eye sentinel
 */
/// <summary>
/// Runs one state at a time. ChangeState only queues the next state; it is entered at the start of the
/// next Tick, so a state never changes in the middle of its own update.
/// </summary>
public sealed class StateMachine<TState> where TState : class, IState
{
    /// <summary>The state that is currently running (null before the first Tick).</summary>
    public TState Current { get; private set; }
    /// <summary>The state that will be entered on the next Tick, if any.</summary>
    public TState Pending { get; private set; }

    /// <summary>Queues a state change for the next tick; a later call in the same frame replaces it.</summary>
    public void ChangeState(TState next)
    {
        if (next != null)
            Pending = next;
    }

    /// <summary>Applies any pending state change, then ticks the current state.</summary>
    public void Tick(float deltaTime)
    {
        ApplyPending();
        Current?.Tick(deltaTime);
    }

    /// <summary>Exits the current state and enters the pending one.</summary>
    private void ApplyPending()
    {
        if (Pending == null)
            return;
        var next = Pending;
        Pending = null; // cleared first so Enter() may queue another change
        Current?.Exit();
        Current = next;
        Current.Enter();
    }
}
