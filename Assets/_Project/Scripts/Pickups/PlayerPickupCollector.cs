using UnityEngine;
using VContainer;

[RequireComponent(typeof(PlayerController))]
public class PlayerPickupCollector : MonoBehaviour
{
    private PickupContext context;

    private IScoreService scoreService;

    [Inject]
    public void Construct(IScoreService scoreService)
    {
        this.scoreService = scoreService;
    }

    private void Start()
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
