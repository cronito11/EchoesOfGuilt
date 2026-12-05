/*
 * Program:        Echoes of Guilt
 * File:           ChallengeInput.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    Null-safe helpers for the "Challenge" action map (Direction / Confirm), so the panic mini-
 *                 games can be played with keyboard or gamepad as well as the mouse. A missing reference only
 *                 disables keyboard/gamepad play.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-03  Yu-Hsuan Chen  Add keyboard/controller input to mini games
 */
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Null-safe helpers for reading the Challenge input actions in the panic mini-games.</summary>
public static class ChallengeInput
{
    /// <summary>Enables or disables an input action, ignoring missing references.</summary>
    public static void SetEnabled(InputActionReference reference, bool enabled)
    {
        InputAction action = reference != null ? reference.action : null;
        if (action == null) return;
        if (enabled) action.Enable();
        else action.Disable();
    }

    /// <summary>True on the frame the action was pressed.</summary>
    public static bool WasPressed(InputActionReference reference)
    {
        InputAction action = reference != null ? reference.action : null;
        return action != null && action.enabled && action.WasPressedThisFrame();
    }

    /// <summary>True while the action is held down.</summary>
    public static bool IsPressed(InputActionReference reference)
    {
        InputAction action = reference != null ? reference.action : null;
        return action != null && action.enabled && action.IsPressed();
    }

    /// <summary>Reads the action as a direction clamped to length 1 (zero if unavailable).</summary>
    public static Vector2 ReadVector(InputActionReference reference)
    {
        InputAction action = reference != null ? reference.action : null;
        return action != null && action.enabled ? Vector2.ClampMagnitude(action.ReadValue<Vector2>(), 1f) : Vector2.zero;
    }

    /// <summary>Logs a warning when keyboard/gamepad references were not assigned in the prefab.</summary>
    public static void WarnIfMissing(Object context, params InputActionReference[] references)
    {
        foreach (InputActionReference reference in references)
        {
            if (reference != null && reference.action != null) continue;
            Debug.LogWarning($"{context.name}: assign the Challenge/Direction and Challenge/Confirm input actions " +
                             "to enable keyboard and gamepad play.", context);
            return;
        }
    }
}
