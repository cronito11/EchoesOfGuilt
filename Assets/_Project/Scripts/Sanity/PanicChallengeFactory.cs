using System;
using UnityEngine;

public sealed class PanicChallengeFactory : IPanicChallengeFactory
{
    private readonly IObjectPoolService pool;
    private readonly PanicChallengeCatalog catalog;

    public PanicChallengeFactory(
        IObjectPoolService pool,
        PanicChallengeCatalog catalog)
    {
        this.pool = pool;
        this.catalog = catalog;
    }

    public PanicChallenge Create(
        PanicChallengeType type,
        float duration,
        Transform parent)
    {
        if (duration <= 0f)
            throw new ArgumentOutOfRangeException(nameof(duration));

        PanicChallenge prefab = catalog.GetPrefab(type);

        Vector3 position = parent != null
            ? parent.position
            : Vector3.zero;

        Quaternion rotation = parent != null
            ? parent.rotation
            : Quaternion.identity;

        PanicChallenge instance = pool.Spawn(
            prefab,
            position,
            rotation
        );

        instance.transform.SetParent(parent, false);
        instance.Configure(duration);

        return instance;
    }

    public void Release(PanicChallenge challenge)
    {
        if (challenge == null)
            return;

        challenge.Cancel();
        pool.Despawn(challenge);
    }
}