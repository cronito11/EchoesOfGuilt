using System;
using UnityEngine;

[Serializable]
public struct DeathSequenceTiming
{
    [Tooltip("Extra pause after the death animation finishes before the menu appears.")]
    [Min(0f)] public float menuDelay;
    [Tooltip("Safety limit: end the encounter after this many seconds even if the death animation never reports finishing.")]
    [Min(0f)] public float maxWait;

    public static DeathSequenceTiming Default => new() { menuDelay = 0.5f, maxWait = 8f };
}
