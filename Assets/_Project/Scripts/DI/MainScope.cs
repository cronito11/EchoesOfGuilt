using UnityEngine;
using VContainer;
using VContainer.Unity;

public class MainScope : LifetimeScope
{
    [SerializeField]
    private PanicChallengeCatalog challengeCatalog;
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
        builder.RegisterComponentInHierarchy<ObjectPoolManager>().As<IObjectPoolService>();
        builder.RegisterComponentInHierarchy<PanicController>();

        var spawner = FindAnyObjectByType<PickupSpawner>();
        if (spawner != null)
                builder.RegisterComponent(spawner);
        builder.RegisterComponentInHierarchy<EncounterTimer>();
        builder.RegisterComponentInHierarchy<EndMenuUI>();
        builder.RegisterComponentInHierarchy<PauseMenu>();

        var messageBox = FindAnyObjectByType<MessageBox>();
        if (messageBox != null)
            builder.RegisterComponent(messageBox).As<IHudMessageService>();
        builder.RegisterInstance(challengeCatalog);

        builder.Register<PanicChallengeFactory>(Lifetime.Scoped)
            .As<IPanicChallengeFactory>();
    }
}