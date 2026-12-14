/*
 * Program:        Echoes of Guilt
 * File:           RootLifetimeScope.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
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
 *   2026-12-03  Chiayi Lin                  Add difficulty effect
 *   2026-12-04  Chiayi Lin                  Add volume settings
 *   2026-12-06  Ernest Kukurudziak          Added cutscenes 2 and 3, between level scene
 */
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
// External code: VContainer (hadashiA, MIT) - https://github.com/hadashiA/VContainer
using VContainer;
using VContainer.Unity;

/// <summary>Global VContainer scope for services shared by all scenes (scene loading, scoring).</summary>
public class RootLifetimeScope : LifetimeScope
{
    [SerializeField] private ScoringConfig scoringConfig;
    [SerializeField] private LevelCatalog levelCatalog;
    [SerializeField] private DifficultyConfig difficultyConfig;
    // MainMixer: its exposed MusicVolume / SFXVolume parameters are driven by the Options volume sliders.
    [SerializeField] private AudioMixer audioMixer;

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
        builder.Register<PlayerCarryOver>(Lifetime.Singleton);
        builder.Register<RunProgress>(Lifetime.Singleton);

        // Music / SFX volume: applied to the mixer at startup, changed in the Options popup.
        // RegisterEntryPoint: VContainer calls its Start once; Singleton = one instance for the whole game.
        if (audioMixer == null)
            Debug.LogError("RootLifetimeScope: assign the Audio Mixer (MainMixer). Volume sliders won't change the sound.", this);
        builder.RegisterEntryPoint(_ => new VolumeSettings(audioMixer), Lifetime.Singleton).AsSelf();
    }
}
/// <summary>Placeholder for future global game state.</summary>
public class GameManager
{

}
