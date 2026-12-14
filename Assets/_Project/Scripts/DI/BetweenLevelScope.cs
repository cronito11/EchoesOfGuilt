/*
 * Program:        Echoes of Guilt
 * File:           BetweenLevelScope.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    VContainer scope for the between-level scene.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */
using VContainer;
using VContainer.Unity;

/// <summary>VContainer scope for the between-level scene.</summary>
public class BetweenLevelScope : LifetimeScope
{
    /// <summary>Registers the scene's time manager, pause menu, player, HUD and controller.</summary>
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
        builder.RegisterComponentInHierarchy<PauseMenu>();
        builder.RegisterComponentInHierarchy<PlayerController>();
        builder.RegisterComponentInHierarchy<PlayerHud>();
        builder.RegisterComponentInHierarchy<BetweenLevelController>();
    }
}