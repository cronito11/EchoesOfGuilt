using VContainer;
using VContainer.Unity;

public class MainScope : LifetimeScope
{
        protected override void Configure(IContainerBuilder builder)
        {
                builder.RegisterComponentInHierarchy<TimeManager>();
                builder.RegisterComponentInHierarchy<ObjectPoolManager>().As<IObjectPoolService>();
                builder.RegisterComponentInHierarchy<PickupPool>();
                builder.RegisterComponentInHierarchy<PickupSpawner>();
                builder.RegisterComponentInHierarchy<EncounterTimer>();
        }
}