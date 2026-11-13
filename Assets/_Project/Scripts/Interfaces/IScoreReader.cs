/*
 * Program:        Echoes of Guilt
 * File:           IScoreReader.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-01
 * Description:    Read-only interface for reading the current score breakdown.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Siying Li  Add Scoring
 */
using System;

/// <summary>Read-only view of the score, used by HUD and end-menu UI.</summary>
public interface IScoreReader
{
    int BossCompletionPoints { get; }
    int TimeBonus { get; }
    int FragmentPoints { get; }
    int PanicPreventionPoints { get; }
    int BonusPoints { get; }
    int TotalScore { get; }
    float EncounterTime { get; }

    event Action OnScoreChanged;

}