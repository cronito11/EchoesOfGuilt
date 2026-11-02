using UnityEngine;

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
