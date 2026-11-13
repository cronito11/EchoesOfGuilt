/*
 * Program:        Echoes of Guilt
 * File:           RootBootstrap.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Creates the persistent root VContainer scope before the first scene loads.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
using UnityEngine;

/// <summary>Creates the persistent RootLifetimeScope before the first scene loads.</summary>
public static class RootBootstrap
{
    private static GameObject rootInstance;

    // Unity calls this automatically before the first scene loads.
    /// <summary>Creates the root scope from Resources if it does not exist yet.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (rootInstance != null)
            return;

        var prefab = Resources.Load<GameObject>("RootLifetimeScope");

        if (prefab == null)
        {
            Debug.LogError(
                "RootLifetimeScope prefab was not found in Resources.");
            return;
        }

        rootInstance = Object.Instantiate(prefab);
        Object.DontDestroyOnLoad(rootInstance);
    }
}