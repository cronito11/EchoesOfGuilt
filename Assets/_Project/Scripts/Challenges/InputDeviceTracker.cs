/*
 * Program:        Echoes of Guilt
 * File:           InputDeviceTracker.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    Remembers the last device type the player used (mouse, keyboard or gamepad) so UI can show
 *                 matching button prompts.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-03  Yu-Hsuan Chen  Add keyboard/controller input to mini games
 */
using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Kind of device the player last used.</summary>
public enum InputScheme { Mouse, Keyboard, Gamepad }

/// <summary>Tracks the last device the player used so prompts can match it.</summary>
public static class InputDeviceTracker
{
    private static bool initialized;
    private static InputScheme current = InputScheme.Mouse;
    private static Action<InputScheme> changed;

    public static InputScheme Current
    {
        get { EnsureInitialized(); return current; }
    }

    public static event Action<InputScheme> Changed
    {
        add { EnsureInitialized(); changed += value; }
        remove { changed -= value; }
    }

    /// <summary>Resets the static state at the start of each play session.</summary>
    // Domain reload may be disabled in the Editor, so reset static state on each play session.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (initialized) InputSystem.onActionChange -= OnActionChange;
        initialized = false;
        current = InputScheme.Mouse;
        changed = null;
    }

    /// <summary>Starts listening to input actions the first time the tracker is used.</summary>
    private static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;
        InputSystem.onActionChange += OnActionChange;
    }

    /// <summary>Switches the current scheme when an action is performed on a different kind of device.</summary>
    private static void OnActionChange(object actionOrMap, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed || actionOrMap is not InputAction action) return;
        InputDevice device = action.activeControl?.device;
        if (device == null) return;

        InputScheme scheme;
        if (device is Keyboard) scheme = InputScheme.Keyboard;
        else if (device is Gamepad || device is Joystick) scheme = InputScheme.Gamepad;
        else if (device is Pointer) scheme = InputScheme.Mouse; // Mouse, Pen and Touchscreen derive from Pointer.
        else return;

        if (scheme == current) return;
        current = scheme;
        changed?.Invoke(scheme);
    }
}
