/*
 * Program:        Echoes of Guilt
 * File:           RootLifetimeScope.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-02
 * Description:    Root (global) VContainer scope for services that live across scenes.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-11-01  Siying Li                   Add Scoring
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 *   2026-11-12  Chiayi Lin                  Add Level2Scene
 *   2026-12-02  Chiayi Lin                  Add difficulty settings
 *   2026-12-02  Chiayi Lin                  Add difficulty rules and carry-over between bosses
 */
using System;
using System.Collections.Generic;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - https://github.com/hadashiA/VContainer
using VContainer;
using VContainer.Unity;

/// <summary>Global VContainer scope for services shared by all scenes (scene loading, scoring).</summary>
public class RootLifetimeScope : LifetimeScope
{
    [SerializeField] private ScoringConfig scoringConfig;
    [SerializeField] private LevelCatalog levelCatalog;
    [SerializeField] private DifficultyConfig difficultyConfig;

    /// <summary>Registers the global services.</summary>
    protected override void Configure(IContainerBuilder builder)
    {
        // Singleton = one instance for the whole game.
        builder.Register<GameManager>(Lifetime.Singleton);
        builder.RegisterComponentInHierarchy<GameSceneManager>().As<IGameSceneManager>();

        builder.RegisterInstance(scoringConfig);
        builder.RegisterInstance(levelCatalog);
        // AsImplementedInterfaces + AsSelf: available as IScoreService, IScoreReader and ScoringManager.
        builder.Register<ScoringManager>(Lifetime.Singleton)
            .AsImplementedInterfaces()
            .AsSelf();

        // One difficulty for the whole game: set in the main menu, read by the levels.
        if (difficultyConfig == null)
        {
            Debug.LogError("RootLifetimeScope: assign a Difficulty Config. Using the default rules.", this);
            difficultyConfig = ScriptableObject.CreateInstance<DifficultyConfig>();
        }
        builder.RegisterInstance(difficultyConfig);
        builder.Register<DifficultySettings>(Lifetime.Singleton);
        // Health and sanity carried from one boss level into the next.
        builder.Register<PlayerCarryOver>(Lifetime.Singleton);
    }
}
/// <summary>Placeholder for future global game state.</summary>
public class GameManager
{

}
