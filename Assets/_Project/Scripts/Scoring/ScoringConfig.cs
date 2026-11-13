/*
 * Program:        Echoes of Guilt
 * File:           ScoringConfig.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-01
 * Description:    ScriptableObject with all scoring values.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Siying Li  Add Scoring
 */
using UnityEngine;

/// <summary>Data asset with the point values used by ScoringManager.</summary>
[CreateAssetMenu(menuName = "Game/Scoring Config")]
public class ScoringConfig : ScriptableObject
{
    public int bossClearPoints = 1000;
    public int fragmentPoints = 1000;
    public int panicPreventionPoints = 50;
    public int maxPanicBonusesperEncounter = 5; 

    public int maxTimeBonus = 500;
    public float targetClearTime = 180f;

}
