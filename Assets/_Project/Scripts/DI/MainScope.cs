/*
 * Program:        Echoes of Guilt
 * File:           MainScope.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-03
 * Description:    Per-scene VContainer scope: registers scene objects, services and the encounter flow.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-10-31  Yu-Hsuan Chen               Add random drop table and pickups
 *   2026-11-01  Chiayi Lin                  Add attack
 *   2026-11-01  Siying Li                   Add Scoring
 *   2026-11-06  Yu-Hsuan Chen               Add Level1Scene and use ObjectPool for pickup
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-11  Chiayi Lin                  Add EndMenu
 *   2026-11-12  Siying Li                   Add HUD hp, sanity bars, message box
 *   2026-11-12  Yu-Hsuan Chen               Add Encounter scripts
 *   2026-11-12  Ernest Kukurudziak          added Pause Menu
 *   2026-12-02  Chiayi Lin                  Pass difficulty and carry-over to EncounterFlow
 *   2026-12-03  Chiayi Lin                  Add difficulty effect
 */
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - https://github.com/hadashiA/VContainer
using VContainer;
using VContainer.Unity;

/// <summary>Scene VContainer scope that registers this scene's managers and UI for [Inject].</summary>
public class MainScope : LifetimeScope
{
    [SerializeField]
    private PanicChallengeCatalog challengeCatalog;

    [Header("Scene objects (leave empty if this scene has none)")]
    [SerializeField] private PlayerController player;
    [SerializeField] private BossHealth boss;
    [SerializeField] private PickupSpawner pickupSpawner;

    /// <summary>Registers all scene services with the VContainer builder.</summary>
    protected override void Configure(IContainerBuilder builder)
    {
        // RegisterComponentInHierarchy finds the component in the scene and shares one instance.
        builder.RegisterComponentInHierarchy<TimeManager>();
        // .As<T>() lets other scripts ask for the interface instead of the concrete class.
        builder.RegisterComponentInHierarchy<ObjectPoolManager>().As<IObjectPoolService>();
        builder.RegisterComponentInHierarchy<PanicController>();

        if (pickupSpawner != null)
            builder.RegisterComponent(pickupSpawner);
        builder.RegisterComponentInHierarchy<EncounterTimer>();
        builder.RegisterComponentInHierarchy<EndMenuUI>();
        builder.RegisterComponentInHierarchy<PauseMenu>();

        // RegisterEntryPoint: VContainer creates EncounterFlow and calls its Start/Dispose; Scoped = lives as long as
        // this scene.
        builder.RegisterEntryPoint(resolver => new EncounterFlow(
                player,
                boss,
                resolver.Resolve<TimeManager>(),
                resolver.Resolve<EncounterTimer>(),
                resolver.Resolve<PanicController>(),
                resolver.Resolve<LevelCatalog>(),
                resolver.Resolve<DifficultySettings>(),
                resolver.Resolve<PlayerCarryOver>()),
            Lifetime.Scoped);

        // The message box is optional (menu scenes have no HUD).
        var messageBox = FindAnyObjectByType<MessageBox>();
        if (messageBox != null)
            builder.RegisterComponent(messageBox).As<IHudMessageService>();
        builder.RegisterInstance(challengeCatalog);

        // Plain C# class created by VContainer, one per scene scope.
        builder.Register<PanicChallengeFactory>(Lifetime.Scoped)
            .As<IPanicChallengeFactory>();
    }
}