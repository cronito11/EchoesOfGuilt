using UnityEngine;

public sealed class PooledParticleRestart : MonoBehaviour, IPoolable
{
    [SerializeField] private ParticleSystem rootFx;

    private bool pendingPlay;

    public void OnSpawned()
    {
        if (rootFx == null)
            return;
        rootFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        pendingPlay = true;
    }

    public void OnDespawned()
    {
        pendingPlay = false;
        if (rootFx != null)
            rootFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void LateUpdate()
    {
        if (!pendingPlay)
            return;
        pendingPlay = false;
        rootFx.Play(true);
    }
}
