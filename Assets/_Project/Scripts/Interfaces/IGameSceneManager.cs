/*
 * Program:        Echoes of Guilt
 * File:           IGameSceneManager.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-11
 * Description:    Interface for the service that loads scenes with a transition.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 */
/// <summary>Loads game scenes and reports whether a transition is in progress.</summary>
public interface IGameSceneManager
{
    bool IsTransitioning { get; }

    /// <summary>Starts loading a scene with the fade transition.</summary>
    bool LoadScene(string sceneName);
}