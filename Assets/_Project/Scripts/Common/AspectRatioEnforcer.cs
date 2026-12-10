/*
 * Program:        Echoes of Guilt
 * File:           AspectRatioEnforcer.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-09
 * Description:    Keeps the game at 16:9 on non-16:9 displays (21:9, 16:10, 4:3) by requesting a 16:9 resolution;
 *                 Fullscreen Window mode then adds black bars (letterbox/pillarbox). Spawns itself before the
 *                 first scene loads, so no scene setup is needed.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-09  Yu-Hsuan Chen  Add 16:9 aspect ratio enforcement with black bars
 */
using UnityEngine;

/// <summary>Requests a 16:9 resolution in fullscreen and windowed mode so non-16:9 displays get black bars.</summary>
public sealed class AspectRatioEnforcer : MonoBehaviour
{
    private const float TargetAspect = 16f / 9f;
    private const float AspectTolerance = 0.01f;
    private const float CheckInterval = 0.5f;

    // Windowed sizes, largest first. One is used only if it is smaller than the display in both dimensions,
    // leaving room for the title bar and taskbar.
    private static readonly Vector2Int[] WindowedSizes =
    {
        new Vector2Int(2560, 1440),
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720),
    };

    private float nextCheckTime;
    private bool lastFullScreen;
    private int lastDisplayWidth;
    private int lastDisplayHeight;

    // The editor Game view ignores Screen.SetResolution; set the Game view to 16:9 there instead.
    /// <summary>Creates the persistent enforcer object in builds before the first scene loads.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Application.isEditor) return;

        var go = new GameObject(nameof(AspectRatioEnforcer));
        DontDestroyOnLoad(go);
        go.AddComponent<AspectRatioEnforcer>();
    }

    /// <summary>Applies the 16:9 resolution once at startup.</summary>
    private void Start()
    {
        Apply();
    }

    /// <summary>Re-applies after Alt+Enter (fullscreen/windowed) or moving the window to another monitor.</summary>
    private void Update()
    {
        if (Time.unscaledTime < nextCheckTime) return;
        nextCheckTime = Time.unscaledTime + CheckInterval;

        var display = Screen.mainWindowDisplayInfo;
        if (Screen.fullScreen != lastFullScreen
            || display.width != lastDisplayWidth
            || display.height != lastDisplayHeight)
        {
            Apply();
        }
    }

    /// <summary>Sets the resolution to the 16:9 target for the current display and mode, if it differs.</summary>
    private void Apply()
    {
        var display = Screen.mainWindowDisplayInfo;
        lastFullScreen = Screen.fullScreen;
        lastDisplayWidth = display.width;
        lastDisplayHeight = display.height;

        if (display.width <= 0 || display.height <= 0) return;

        var target = Screen.fullScreen
            ? GetFullScreenTarget(display.width, display.height)
            : GetWindowedTarget(display.width, display.height);

        if (Screen.width != target.x || Screen.height != target.y)
            Screen.SetResolution(target.x, target.y, Screen.fullScreenMode);
    }

    /// <summary>The largest 16:9 resolution that fits the display.</summary>
    private static Vector2Int GetFullScreenTarget(int displayWidth, int displayHeight)
    {
        int width = displayWidth;
        int height = displayHeight;
        float displayAspect = displayWidth / (float)displayHeight;

        // Wider than 16:9 (21:9) -> bars on the left/right; narrower (16:10, 4:3) -> bars on the top/bottom.
        if (displayAspect > TargetAspect + AspectTolerance)
            width = Mathf.RoundToInt(displayHeight * TargetAspect);
        else if (displayAspect < TargetAspect - AspectTolerance)
            height = Mathf.RoundToInt(displayWidth / TargetAspect);

        return new Vector2Int(width, height);
    }

    /// <summary>The largest preset 16:9 window size smaller than the display (1280x720 if none fits).</summary>
    private static Vector2Int GetWindowedTarget(int displayWidth, int displayHeight)
    {
        foreach (var size in WindowedSizes)
        {
            if (size.x < displayWidth && size.y < displayHeight)
                return size;
        }

        return WindowedSizes[WindowedSizes.Length - 1];
    }
}
