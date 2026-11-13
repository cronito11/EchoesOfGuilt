/*
 * Program:        Echoes of Guilt
 * File:           IHudMessageService.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    Interface for showing short text messages on the HUD message box.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Siying Li  Add HUD hp, sanity bars, message box
 */
/// <summary>Shows short messages in the HUD message box (e.g. pickup or panic hints).</summary>
public interface IHudMessageService
{
    /// <summary>Shows a message for the default duration.</summary>
    void Show(string message);
    /// <summary>Shows a message for a custom duration.</summary>
    void Show(string message, float duration);
    /// <summary>Hides the current message immediately.</summary>
    void Clear();
}
