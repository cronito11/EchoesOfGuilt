using UnityEngine;

public interface IPanicChallengeFactory
{
    PanicChallenge Create(
        PanicChallengeType type,
        float duration,
        Transform parent
    );

    void Release(PanicChallenge challenge);
}