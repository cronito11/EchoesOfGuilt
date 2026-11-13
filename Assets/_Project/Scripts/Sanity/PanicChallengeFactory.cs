/*
 * Program:        Echoes of Guilt
 * File:           PanicChallengeFactory.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Creates panic challenges from the catalog using the object pool.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using System;
using UnityEngine;

/// <summary>Factory that spawns pooled challenge prefabs from the catalog.</summary>
public sealed class PanicChallengeFactory : IPanicChallengeFactory
{
    private readonly IObjectPoolService pool;
    private readonly PanicChallengeCatalog catalog;

    /// <summary>Creates the factory.</summary>
    public PanicChallengeFactory(
        IObjectPoolService pool,
        PanicChallengeCatalog catalog)
    {
        this.pool = pool;
        this.catalog = catalog;
    }

    /// <summary>Spawns a challenge under the UI parent and sets its time limit.</summary>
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

        // GUI: worldPositionStays = false keeps the prefab's RectTransform layout inside the challenge panel.
        instance.transform.SetParent(parent, false);
        instance.Configure(duration);

        return instance;
    }

    /// <summary>Cancels a challenge and returns it to the pool.</summary>
    public void Release(PanicChallenge challenge)
    {
        if (challenge == null)
            return;

        challenge.Cancel();
        pool.Despawn(challenge);
    }
}