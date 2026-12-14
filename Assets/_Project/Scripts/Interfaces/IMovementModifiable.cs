/*
 * Program:        Echoes of Guilt
 * File:           IMovementModifiable.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Contract for characters whose movement speed can be slowed by hazards.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add movement modifiers for Level2 boss hazards
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 */
/// <summary>Implemented by characters whose move speed hazards can change (e.g. a slowing floor zone).</summary>
public interface IMovementModifiable
{
    /// <summary>Applies a speed multiplier from a source; the same source replaces its earlier value.</summary>
    void AddSpeedModifier(object source, float multiplier);
    /// <summary>Removes the multiplier from <paramref name="source"/>; does nothing if it has none.</summary>
    void RemoveSpeedModifier(object source);
}
