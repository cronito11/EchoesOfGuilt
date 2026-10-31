using UnityEngine;

public class MemoryFragmentPickup : PickupBase
{
    [SerializeField] private int scoreValue = 100;
    [SerializeField] private string fragmentId;

    // TODO: only interactable on Medium/Hard difficulty
    // TODO: can be destroyed by boss hazards
    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"MemoryFragmentPickup collected. Score Value: {scoreValue}, Fragment ID: {fragmentId}");
        // TODO: ScoreManager not implemented yet
        context.Score?.AddScore(scoreValue);

        // TODO: notify diary/narrative system with fragmentId
    }
}
