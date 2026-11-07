using UnityEngine;

public abstract class BossState : IBossState
{
    protected readonly IBossContext Context;
    protected BossState(IBossContext context) => Context = context;
    public virtual void Enter() { }
    public abstract void Tick(float deltaTime);
    public virtual void Exit() { }
}

public abstract class BossTimedState : BossState
{
    private float remaining;
    protected BossTimedState(IBossContext context, float duration) : base(context)
        => remaining = Mathf.Max(0f, duration);

    protected abstract void Complete();

    public override void Tick(float deltaTime)
    {
        remaining -= deltaTime;
        if (remaining <= 0f)
            Complete();
    }
}
