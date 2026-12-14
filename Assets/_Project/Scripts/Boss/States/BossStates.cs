/*
 * Program:        Echoes of Guilt
 * File:           BossStates.cs
 * Author:         Chiayi Lin
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Concrete boss states: intro, select, telegraph, attack, recovery, phase transition, stand-down, defeated.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin     Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen  Add BossTelegraph
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-11  Yu-Hsuan Chen  Add Boss model and animations
 *   2026-11-12  Yu-Hsuan Chen  Add player animations
 *   2026-11-16  Yu-Hsuan Chen  Clear attack-phase warnings on phase change and defeat
 *   2026-11-18  Yu-Hsuan Chen  Pass the telegraph time to the boss animation
 *   2026-11-18  Yu-Hsuan Chen  Play the boss intro animation
 *   2026-11-18  Chiayi Lin     Add charging VFX and Boss2 GraspingShadows and RestrictingChains VFX
 *   2026-11-19  Yu-Hsuan Chen  Report the end of the intro so the encounter can start
 *   2026-11-19  Chiayi Lin     Fade warnings out on phase change, stand-down and defeat
 *   2026-11-19  Yu-Hsuan Chen  Report the start of the intro for the intro cinematic
 *   2026-12-04  Siying Li      Add Boss sounds effects - intro, attacks, death
 */
using UnityEngine;

/// <summary>Intro: the boss is shielded and invulnerable for a short time before attacking.</summary>
public sealed class BossIntroductionState : BossTimedState
{
    /// <summary>Creates the intro state.</summary>
    public BossIntroductionState(IBossContext context) : base(context, context.Data.introDuration) { }
    /// <summary>Turns on invulnerability and the shield.</summary>
    public override void Enter()
    {
        Context.Health.IsInvulnerable = true;
        Context.SetShieldVisible(true);
        if (Context.Anim != null) Context.Anim.PlayIntro();
        Context.NotifyIntroStarted();
    }
    /// <summary>Starts the encounter and moves on to choosing the first attack.</summary>
    protected override void Complete()
    {
        Context.NotifyIntroFinished();
        Context.ChangeState(new BossSelectAttackState(Context));
    }
    /// <summary>Turns off invulnerability and the shield.</summary>
    public override void Exit()
    {
        Context.Health.IsInvulnerable = false;
        Context.SetShieldVisible(false);
    }
}

/// <summary>Picks a weighted random attack for the current phase and starts its telegraph.</summary>
public sealed class BossSelectAttackState : BossState
{
    /// <summary>Creates the state.</summary>
    public BossSelectAttackState(IBossContext context) : base(context) { }
    /// <summary>Picks an attack and switches to the telegraph state.</summary>
    public override void Tick(float deltaTime)
    {
        var data = Context.CurrentPhase?.PickAttack();
        if (data == null)
        {
            Debug.LogError("Boss phase has no valid attacks.");
            return;
        }
        Context.CurrentAttack = data.CreateRun(Context);
        Context.ChangeState(new BossTelegraphState(Context, data, Context.CurrentAttack));
    }
}

/// <summary>Telegraph: plays the attack wind-up and shows the warning areas.</summary>
public sealed class BossTelegraphState : BossTimedState
{
    private readonly BossAttackData data;
    private readonly BossAttackRun run;
    /// <summary>Creates the state.</summary>
    public BossTelegraphState(IBossContext context, BossAttackData data, BossAttackRun run)
        : base(context, data.telegraphDuration)
    {
        this.data = data;
        this.run = run;
    }
    /// <summary>Starts the attack animation and the attack's telegraph.</summary>
    public override void Enter()
    {
        // The attack animation starts with the warning so the wind-up reads as the telegraph.
        if (Context.Anim != null) Context.Anim.PlayAttack(data.animationIndex, data.telegraphDuration);
        Context.PlayAttackSfx();
        run.BeginTelegraph();
    }
    /// <summary>Updates the telegraph and the timer.</summary>
    public override void Tick(float deltaTime)
    {
        run.TickTelegraph(deltaTime);
        base.Tick(deltaTime);
    }
    /// <summary>Switches to the active attack state.</summary>
    protected override void Complete()
        => Context.ChangeState(new BossActiveAttackState(Context, data, run));
    /// <summary>Removes the warnings.</summary>
    public override void Exit() => Context.ClearTelegraphs();
}

/// <summary>Active attack: the attack runtime spawns and updates its hazards.</summary>
public sealed class BossActiveAttackState : BossTimedState
{
    private readonly BossAttackData data;
    private readonly BossAttackRun run;
    /// <summary>Creates the state.</summary>
    public BossActiveAttackState(IBossContext context, BossAttackData data, BossAttackRun run)
        : base(context, data.attackDuration)
    {
        this.data = data;
        this.run = run;
    }
    /// <summary>Starts the attack.</summary>
    public override void Enter() => run.BeginAttack();
    /// <summary>Updates the attack and the timer.</summary>
    public override void Tick(float deltaTime)
    {
        run.TickAttack(deltaTime);
        base.Tick(deltaTime);
    }
    /// <summary>Switches to recovery.</summary>
    protected override void Complete()
        => Context.ChangeState(new BossRecoveryState(Context, data.recoveryDuration));
    /// <summary>Removes warnings shown during the attack (e.g. floor markers) as soon as it ends.</summary>
    public override void Exit() => Context.ClearTelegraphs();
}

/// <summary>Recovery: short pause after an attack, giving the player a window to fight back.</summary>
public sealed class BossRecoveryState : BossTimedState
{
    /// <summary>Creates the state.</summary>
    public BossRecoveryState(IBossContext context, float duration) : base(context, duration) { }
    /// <summary>Clears the current attack.</summary>
    public override void Enter() => Context.CurrentAttack = null;
    /// <summary>Goes back to choosing an attack.</summary>
    protected override void Complete() => Context.ChangeState(new BossSelectAttackState(Context));
}

/// <summary>Phase transition: clears hazards and optionally shields the boss before the next phase.</summary>
public sealed class BossPhaseTransitionState : BossTimedState
{
    /// <summary>Creates the state.</summary>
    public BossPhaseTransitionState(IBossContext context) : base(context, context.Data.phaseTransitionDuration) { }
    /// <summary>Clears hazards and turns on the shield if the data says so.</summary>
    public override void Enter()
    {
        Context.ClearHazards();
        // Some attacks keep warnings during their attack phase (e.g. staggered shadow columns).
        Context.ClearTelegraphs(true);
        Context.CurrentAttack = null;
        Context.Health.IsInvulnerable = Context.Data.invulnerableDuringTransition;
        Context.SetShieldVisible(Context.Data.invulnerableDuringTransition);
    }
    /// <summary>Goes back to choosing an attack in the new phase.</summary>
    protected override void Complete() => Context.ChangeState(new BossSelectAttackState(Context));
    /// <summary>Removes the shield.</summary>
    public override void Exit()
    {
        Context.Health.IsInvulnerable = false;
        Context.SetShieldVisible(false);
    }
}

// The player died: clear the arena and stop attacking. Invulnerable so late shots can't flip the result.
/// <summary>Stand-down: entered when the player dies.</summary>
public sealed class BossStandDownState : BossState
{
    /// <summary>Creates the state.</summary>
    public BossStandDownState(IBossContext context) : base(context) { }
    /// <summary>Clears all hazards and warnings and makes the boss invulnerable.</summary>
    public override void Enter()
    {
        Context.ClearHazards();
        Context.ClearTelegraphs(true);
        Context.CurrentAttack = null;
        Context.Health.IsInvulnerable = true;
        Context.SetShieldVisible(false);
    }
    /// <summary>Does nothing; the boss just waits.</summary>
    public override void Tick(float deltaTime) { }
}

/// <summary>Defeated: the boss died; clears hazards while the death animation plays.</summary>
public sealed class BossDefeatedState : BossState
{
    /// <summary>Creates the state.</summary>
    public BossDefeatedState(IBossContext context) : base(context) { }
    /// <summary>Clears hazards and makes the boss invulnerable.</summary>
    public override void Enter()
    {
        Context.ClearHazards();
        Context.ClearTelegraphs(true);
        Context.CurrentAttack = null;
        Context.Health.IsInvulnerable = true;
        Context.SetShieldVisible(false); // invulnerable, but a shield on a dead boss would read wrong
    }
    /// <summary>Does nothing.</summary>
    public override void Tick(float deltaTime) { }
}
