/*
 * Program:        Echoes of Guilt
 * File:           Difficulty.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-02
 * Description:    Difficulty levels the player can choose in Options or before starting a level.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty selection
 */

/// <summary>Game difficulty. Order matches the toggles in the UI (Easy, Medium, Hard).</summary>
public enum Difficulty
{
    Easy = 0,
    Medium = 1,
    Hard = 2
}
