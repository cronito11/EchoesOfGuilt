using UnityEngine;

[CreateAssetMenu(menuName = "Game/Boss/Boss Data")]
public sealed class BossData : ScriptableObject
{
    public int maxHealth = 100;
    public float introDuration = 2f;
    public float phaseTransitionDuration = 1f;
    public bool invulnerableDuringTransition = true;
    public BossPhaseData[] phases;
    [Tooltip("How long the end menu waits for this boss's death animation.")]
    public DeathSequenceTiming deathTiming = DeathSequenceTiming.Default;
}
