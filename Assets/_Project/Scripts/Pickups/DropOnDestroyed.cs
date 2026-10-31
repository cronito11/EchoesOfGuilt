using UnityEngine;
using VContainer;

public class DropOnDestroyed : MonoBehaviour
{
    [SerializeField] private DropTable table;

    private PickupSpawner spawner;

    [Inject]
    public void Construct(PickupSpawner spawner)
    {
        this.spawner = spawner;
    }

    [ContextMenu("Drop")]
    public void Drop()
    {
        if (spawner == null)
        {
            Debug.LogWarning($"{name}: PickupSpawner not injected. Add this object to MainScope's Auto Inject Game Objects.", this);
            return;
        }
        spawner.SpawnFromTable(table, transform.position);
    }
}
