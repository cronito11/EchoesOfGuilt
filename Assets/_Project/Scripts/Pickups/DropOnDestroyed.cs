using UnityEngine;
using VContainer;

public class DropOnDestroyed : MonoBehaviour
{
    [SerializeField] private DropTable table;

    private PickupSpawner spawner;

    [Inject]
    public void Construct(IObjectResolver resolver)
    {
        resolver.TryResolve(out spawner);
    }

    [ContextMenu("Drop")]
    public void Drop()
    {
        if (spawner == null)
        {
            Debug.LogWarning($"{name}: no PickupSpawner. Check the scene has one and this object is in MainScope's Auto Inject Game Objects.", this);
            return;
        }
        spawner.SpawnFromTable(table, transform.position);
    }
}
