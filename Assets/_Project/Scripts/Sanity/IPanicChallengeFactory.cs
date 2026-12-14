/*
 * Program:        Echoes of Guilt
 * File:           IPanicChallengeFactory.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-04
 * Description:    Interface for creating and releasing panic mini-game instances.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 */
using UnityEngine;

/// <summary>Creates panic challenges of a given type and returns them to the pool when done.</summary>
public interface IPanicChallengeFactory
{
    /// <summary>Creates a configured challenge of a type.</summary>
    PanicChallenge Create(
        PanicChallengeType type,
        Transform parent, 
        int difficultyLevel
    );

    /// <summary>Cancels a challenge and returns it to the pool.</summary>
    void Release(PanicChallenge challenge);

    /// <summary>True when the catalog has at least one prefab for this type.</summary>
    bool CanCreate(PanicChallengeType type);
}