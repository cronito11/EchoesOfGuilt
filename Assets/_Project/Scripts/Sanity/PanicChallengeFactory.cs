/*
 * Program:        Echoes of Guilt
 * File:           PanicChallengeFactory.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-04
 * Description:    Creates panic challenges from the catalog using the object pool.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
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
        Transform parent,
        int difficultyLevel)
    {

        (PanicChallenge prefab, float duration) = catalog.GetPrefab(type);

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

    /// <summary>True when the catalog has at least one prefab for this type.</summary>
    public bool CanCreate(PanicChallengeType type) => catalog != null && catalog.Has(type);

    /// <summary>Cancels a challenge and returns it to the pool.</summary>
    public void Release(PanicChallenge challenge)
    {
        if (challenge == null)
            return;

        challenge.Cancel();
        pool.Despawn(challenge);
    }
}