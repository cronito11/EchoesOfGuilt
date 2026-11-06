using VContainer;
using VContainer.Unity;

public class MainScope : LifetimeScope
{
        protected override void Configure(IContainerBuilder builder)
        {
                builder.RegisterComponentInHierarchy<TimeManager>();
                builder.RegisterComponentInHierarchy<ObjectPoolManager>().As<IObjectPoolService>();
                var spawner = FindAnyObjectByType<PickupSpawner>();
                if (spawner != null)
                        builder.RegisterComponent(spawner);
                builder.RegisterComponentInHierarchy<EncounterTimer>();
        }
}