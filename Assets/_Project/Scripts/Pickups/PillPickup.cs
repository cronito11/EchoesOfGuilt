using UnityEngine;

public class PillPickup : PickupBase
{
    [SerializeField] private float healAmount = 20f;
    [SerializeField] private float sanityCost = 10f;

    protected override void OnCollect(PickupContext context)
    {
        Debug.Log($"PillPickup collected. Heal: {healAmount}, Sanity Cost: {sanityCost}");
        context.Health?.Heal(healAmount);
        context.Sanity?.DrainSanity(sanityCost);
    }
}
