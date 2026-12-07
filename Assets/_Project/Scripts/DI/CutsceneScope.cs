using VContainer;
using VContainer.Unity;

public class CutsceneScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
        builder.RegisterComponentInHierarchy<PauseMenu>();
        builder.RegisterComponentInHierarchy<CutsceneController>();
    }
}