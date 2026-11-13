/*
 * Program:        Echoes of Guilt
 * File:           BossAttackRun.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-07
 * Description:    Base class for the runtime part of a boss attack (telegraph phase then attack phase).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin  Add boss state machine
 */
/// <summary>Runtime of one boss attack, driven by the telegraph and attack states.</summary>
public abstract class BossAttackRun
{
    protected readonly IBossContext Context;
    /// <summary>Creates the run.</summary>
    protected BossAttackRun(IBossContext context) => Context = context;
    /// <summary>Called once when the warning (telegraph) phase starts.</summary>
    public virtual void BeginTelegraph() { }
    /// <summary>Called every frame during the telegraph phase.</summary>
    public virtual void TickTelegraph(float deltaTime) { }
    /// <summary>Called once when the attack itself starts.</summary>
    public virtual void BeginAttack() { }
    /// <summary>Called every frame during the attack phase.</summary>
    public virtual void TickAttack(float deltaTime) { }
    /// <summary>Draws debug gizmos for the attack in the Scene view.</summary>
    public virtual void DrawGizmos() { }
}
