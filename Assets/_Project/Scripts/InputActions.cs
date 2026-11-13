/*
 * Program:        Echoes of Guilt
 * File:           InputActions.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Serializable group of the player's Input System action references.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Ernest Kukurudziak          jump
 *   2026-11-05  Ernest Kukurudziak          change jumping, add dash
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using System;
using UnityEngine.InputSystem;

/// <summary>References to the player's input actions (assigned in the CharacterStatsConfig asset).</summary>
[Serializable]
public struct InputActions
{
    public InputActionReference MoveAction;
    public InputActionReference JumpAction;
    public InputActionReference DashAction;
    public InputActionReference ShootAction;
    public InputActionReference CrouchAction;
}
