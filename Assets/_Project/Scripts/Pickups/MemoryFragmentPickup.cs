using UnityEngine;

public class MemoryFragmentPickup : PickupBase
{
    [SerializeField] private string fragmentId;

    // TODO: only interactable on Medium/Hard difficulty
    // TODO: can be destroyed by boss hazards
    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"MemoryFragmentPickup collected. Fragment ID: {fragmentId}");
        context.Score?.AddFragmentScore(fragmentId);

        // TODO: notify diary/narrative system with fragmentId
    }
}
