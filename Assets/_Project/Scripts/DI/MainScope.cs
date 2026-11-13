using UnityEngine;
using VContainer;
using VContainer.Unity;

public class MainScope : LifetimeScope
{
    [SerializeField]
    private PanicChallengeCatalog challengeCatalog;

    [Header("Scene objects (leave empty if this scene has none)")]
    [SerializeField] private PlayerController player;
    [SerializeField] private BossHealth boss;
    [SerializeField] private PickupSpawner pickupSpawner;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
        builder.RegisterComponentInHierarchy<ObjectPoolManager>().As<IObjectPoolService>();
        builder.RegisterComponentInHierarchy<PanicController>();

        if (pickupSpawner != null)
            builder.RegisterComponent(pickupSpawner);
        builder.RegisterComponentInHierarchy<EncounterTimer>();
        builder.RegisterComponentInHierarchy<EndMenuUI>();
        builder.RegisterComponentInHierarchy<PauseMenu>();

        builder.RegisterEntryPoint(resolver => new EncounterFlow(
                player,
                boss,
                resolver.Resolve<TimeManager>(),
                resolver.Resolve<EncounterTimer>(),
                resolver.Resolve<PanicController>(),
                resolver.Resolve<LevelCatalog>()),
            Lifetime.Scoped);

        var messageBox = FindAnyObjectByType<MessageBox>();
        if (messageBox != null)
            builder.RegisterComponent(messageBox).As<IHudMessageService>();
        builder.RegisterInstance(challengeCatalog);

        builder.Register<PanicChallengeFactory>(Lifetime.Scoped)
            .As<IPanicChallengeFactory>();
    }
}