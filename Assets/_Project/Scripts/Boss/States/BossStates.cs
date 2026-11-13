using UnityEngine;

public sealed class BossIntroductionState : BossTimedState
{
    public BossIntroductionState(IBossContext context) : base(context, context.Data.introDuration) { }
    public override void Enter()
    {
        Context.Health.IsInvulnerable = true;
        Context.SetShieldVisible(true);
    }
    protected override void Complete() => Context.ChangeState(new BossSelectAttackState(Context));
    public override void Exit()
    {
        Context.Health.IsInvulnerable = false;
        Context.SetShieldVisible(false);
    }
}

public sealed class BossSelectAttackState : BossState
{
    public BossSelectAttackState(IBossContext context) : base(context) { }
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

public sealed class BossTelegraphState : BossTimedState
{
    private readonly BossAttackData data;
    private readonly BossAttackRun run;
    public BossTelegraphState(IBossContext context, BossAttackData data, BossAttackRun run)
        : base(context, data.telegraphDuration)
    {
        this.data = data;
        this.run = run;
    }
    public override void Enter()
    {
        // The attack animation starts with the warning so the wind-up reads as the telegraph.
        if (Context.Anim != null) Context.Anim.PlayAttack(data.animationIndex);
        run.BeginTelegraph();
    }
    public override void Tick(float deltaTime)
    {
        run.TickTelegraph(deltaTime);
        base.Tick(deltaTime);
    }
    protected override void Complete()
        => Context.ChangeState(new BossActiveAttackState(Context, data, run));
    public override void Exit() => Context.ClearTelegraphs();
}

public sealed class BossActiveAttackState : BossTimedState
{
    private readonly BossAttackData data;
    private readonly BossAttackRun run;
    public BossActiveAttackState(IBossContext context, BossAttackData data, BossAttackRun run)
        : base(context, data.attackDuration)
    {
        this.data = data;
        this.run = run;
    }
    public override void Enter() => run.BeginAttack();
    public override void Tick(float deltaTime)
    {
        run.TickAttack(deltaTime);
        base.Tick(deltaTime);
    }
    protected override void Complete()
        => Context.ChangeState(new BossRecoveryState(Context, data.recoveryDuration));
}

public sealed class BossRecoveryState : BossTimedState
{
    public BossRecoveryState(IBossContext context, float duration) : base(context, duration) { }
    public override void Enter() => Context.CurrentAttack = null;
    protected override void Complete() => Context.ChangeState(new BossSelectAttackState(Context));
}

public sealed class BossPhaseTransitionState : BossTimedState
{
    public BossPhaseTransitionState(IBossContext context) : base(context, context.Data.phaseTransitionDuration) { }
    public override void Enter()
    {
        Context.ClearHazards();
        Context.CurrentAttack = null;
        Context.Health.IsInvulnerable = Context.Data.invulnerableDuringTransition;
        Context.SetShieldVisible(Context.Data.invulnerableDuringTransition);
    }
    protected override void Complete() => Context.ChangeState(new BossSelectAttackState(Context));
    public override void Exit()
    {
        Context.Health.IsInvulnerable = false;
        Context.SetShieldVisible(false);
    }
}

// The player died: clear the arena and stop attacking. Invulnerable so late shots can't flip the result.
public sealed class BossStandDownState : BossState
{
    public BossStandDownState(IBossContext context) : base(context) { }
    public override void Enter()
    {
        Context.ClearHazards();
        Context.ClearTelegraphs();
        Context.CurrentAttack = null;
        Context.Health.IsInvulnerable = true;
        Context.SetShieldVisible(false);
    }
    public override void Tick(float deltaTime) { }
}

public sealed class BossDefeatedState : BossState
{
    public BossDefeatedState(IBossContext context) : base(context) { }
    public override void Enter()
    {
        Context.ClearHazards();
        Context.CurrentAttack = null;
        Context.Health.IsInvulnerable = true;
        Context.SetShieldVisible(false); // invulnerable, but a shield on a dead boss would read wrong
    }
    public override void Tick(float deltaTime) { }
}
