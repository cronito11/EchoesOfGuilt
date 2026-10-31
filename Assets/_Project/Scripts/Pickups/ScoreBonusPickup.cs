using UnityEngine;

public class ScoreBonusPickup : PickupBase
{
    [SerializeField] private int points = 50;

    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"ScoreBonusPickup collected. Points: {points}");
        // TODO: ScoreManager not implemented yet
        context.Score?.AddScore(points);
    }
}
