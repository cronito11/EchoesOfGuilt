using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerPickupCollector : MonoBehaviour
{
    private PickupContext context;

    // TODO: inject IScoreService via [Inject] Construct once ScoreManager is registered in MainScope
    private IScoreService scoreService;

    private void Awake()
    {
        var player = GetComponent<PlayerController>();
        context = new PickupContext(player, player, scoreService);
    }

    private void OnTriggerEnter(Collider other) => Pickup(other.gameObject);

    private void Pickup(GameObject target)
    {
        Debug.Log($"PlayerPickupCollector: Attempting to collect pickup from {target.name}");
        if (target.TryGetComponent<IPickup>(out var pickup))
            pickup.Collect(context);
    }
}
