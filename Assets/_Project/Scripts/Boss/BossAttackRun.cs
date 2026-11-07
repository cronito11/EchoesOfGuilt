public abstract class BossAttackRun
{
    protected readonly IBossContext Context;
    protected BossAttackRun(IBossContext context) => Context = context;
    public virtual void BeginTelegraph() { }
    public virtual void TickTelegraph(float deltaTime) { }
    public virtual void BeginAttack() { }
    public virtual void TickAttack(float deltaTime) { }
    public virtual void DrawGizmos() { }
}
