using VContainer;
using VContainer.Unity;

public class BetweenLevelScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
        builder.RegisterComponentInHierarchy<PauseMenu>();
        builder.RegisterComponentInHierarchy<PlayerController>();
        builder.RegisterComponentInHierarchy<PlayerHud>();
        builder.RegisterComponentInHierarchy<BetweenLevelController>();
    }
}