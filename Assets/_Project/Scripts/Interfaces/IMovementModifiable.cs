/*
 * Program:        Echoes of Guilt
 * File:           IMovementModifiable.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Contract for characters whose movement speed can be slowed by hazards.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add movement modifiers for Level2 boss hazards
 */
/// <summary>Implemented by characters whose move speed hazards can change (e.g. a slowing floor zone).</summary>
public interface IMovementModifiable
{
    /// <summary>
    /// Applies a speed multiplier from <paramref name="source"/> (0.5 = half speed). Calling again with the same
    /// source replaces its value, so a source never stacks with itself.
    /// </summary>
    void AddSpeedModifier(object source, float multiplier);
    /// <summary>Removes the multiplier from <paramref name="source"/>; does nothing if it has none.</summary>
    void RemoveSpeedModifier(object source);
}
