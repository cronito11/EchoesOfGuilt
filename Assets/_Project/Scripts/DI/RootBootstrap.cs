using UnityEngine;

public static class RootBootstrap
{
    private static GameObject rootInstance;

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