/*
 * Program:        Echoes of Guilt
 * File:           CutsceneScope.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    VContainer scope for cutscene scenes.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */
using VContainer;
using VContainer.Unity;

/// <summary>VContainer scope for cutscene scenes.</summary>
public class CutsceneScope : LifetimeScope
{
    /// <summary>Registers the scene's time manager, pause menu and cutscene controller.</summary>
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<TimeManager>();
        builder.RegisterComponentInHierarchy<PauseMenu>();
        builder.RegisterComponentInHierarchy<CutsceneController>();
    }
}