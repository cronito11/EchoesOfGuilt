using VContainer;
using VContainer.Unity;

public class MainScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
    }
}