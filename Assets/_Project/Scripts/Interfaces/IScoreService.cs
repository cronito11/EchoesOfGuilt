/*
 * Program:        Echoes of Guilt
 * File:           IScoreService.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-01
 * Description:    Write interface used by gameplay code to award score.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-01  Siying Li      Add Scoring
 */
/// <summary>Used by gameplay systems to add points to the score.</summary>
public interface IScoreService
{
    /// <summary>Adds generic bonus points.</summary>
    void AddScore(int amount);
    /// <summary>Awards the boss-clear points.</summary>
    void AddBossClearScore();
    /// <summary>Awards points for a memory fragment.</summary>
    void AddFragmentScore(string fragmentId);
    /// <summary>Awards points for preventing a panic attack.</summary>
    void AddPanicBonus();
    /// <summary>Stores the encounter time and computes the time bonus.</summary>
    void RegisterEncounterTime(float seconds);
}
