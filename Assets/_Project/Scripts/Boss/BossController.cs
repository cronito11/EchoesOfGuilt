/*
 * Program:        Echoes of Guilt
 * File:           BossController.cs
 * Author:         Chiayi Lin
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-04
 * Description:    Main boss MonoBehaviour: runs the state machine, phases, hazards, telegraphs and shield.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin                  Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen               Add BossTelegraph
 *   2026-11-07  Yu-Hsuan Chen               Add RumourWave VFX for Level1Boss
 *   2026-11-10  Yu-Hsuan Chen               Add Level1Boss telegraph and attack vfx
 *   2026-11-11  Yu-Hsuan Chen               Add Boss model and animations
 *   2026-11-12  Siying Li                   Add HUD hp, sanity bars, message box
 *   2026-11-12  Yu-Hsuan Chen               Add player animations
 *   2026-11-12  Yu-Hsuan Chen               Add Encounter scripts
 *   2026-11-16  Yu-Hsuan Chen               Use the shared StateMachine and Track non-projectile hazards for Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen               Implement Level2 Boss and eye logic
 *   2026-11-19  Yu-Hsuan Chen               Shield opens once and holds instead of looping
 *   2026-11-19  Yu-Hsuan Chen               Raise IntroFinished when the intro ends
 *   2026-11-19  Chiayi Lin                  Fade hazards and telegraphs out instead of removing them at once
 *   2026-11-19  Chiayi Lin                  Start the fade on death / phase change, before the attack state clears its warnings
 *   2026-11-19  Yu-Hsuan Chen               Intro start event, remaining time and skip for the intro cinematic
 *   2026-12-04  Siying Li                   Per-phase attack, hit and death sounds
 *   2026-12-04  Siying Li                   Attack sound cooldown
 *   2026-12-04  Siying Li                   Attack impact sound
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 */
using System;
using System.Collections.Generic;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager, the pool, PickupSpawner and encounter events.
using VContainer;

/// <summary>Main boss component: runs the state machine, phases, hazards and telegraphs.</summary>
public sealed class BossController : MonoBehaviour, IBossContext, IFrameTick
{
    [SerializeField] private BossData data;
    [SerializeField] private BossHealth health;
    [Tooltip("Optional. Drives the boss model's Animator from the state machine.")]
    [SerializeField] private BossAnimator anim;
    [SerializeField] private Transform player;
    [SerializeField] private Vector3 arenaCenter;
    [SerializeField] private Vector3 arenaSize = new(10f, 5f, 0f);
    [SerializeField] private BossTelegraph telegraphPrefab;
    [Tooltip("Child object shown while the boss is invulnerable (intro, phase transitions). Keep it inactive.")]
    [SerializeField] private GameObject invulnerableShield;
    [Tooltip("Seconds after the shield appears before its particles freeze, so the open effect plays once. 0 = never freeze (loops).")]
    [SerializeField, Min(0f)] private float shieldHoldAfter = 1f;
    [Tooltip("Seconds cleared hazards and warnings take to fade out (no damage meanwhile).")]
    [SerializeField, Min(0.01f)] private float hazardFadeDuration = 0.6f;
    [SerializeField] private string currentStatusDebug;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip introSfx;
    [SerializeField] private AudioClip[] attackSfx;
    [SerializeField, Min(0f)] private float attackSfxCooldown = 2f;
    [SerializeField] private AudioClip deathSfx;
    [SerializeField] private PhaseSfx[] phaseSfx;

    private float nextAttackSfxTime;

    /// <summary>Attack, hit and death sounds for one boss phase.</summary>
    [Serializable]
    private struct PhaseSfx
    {
        public AudioClip[] attackSfx;
        public AudioClip hitSfx;
        public AudioClip deathSfx;
    }

    // Every pooled hazard spawned by an attack (projectiles and other hazards), so they can all be cleared.
    private readonly List<Component> hazards = new();
    private readonly List<BossTelegraph> telegraphs = new();
    private TimeManager timeManager;
    private IObjectPoolService pool;
    private PickupSpawner pickupSpawner;
    // Queued changes are applied at the start of the next Tick, so states never change mid-update.
    private readonly StateMachine<IBossState> stateMachine = new();
    private int phaseIndex;
    private bool defeated;
    private bool standingDown;
    private IEncounterEvents encounterEvents;
    private Coroutine shieldHold;
    // Cleared hazards and telegraphs fade out here before going back to the pool.
    private PooledFadeOut fader;

    public BossData Data => data;
    public BossHealth Health => health;
    public BossAnimator Anim => anim;
    public Transform Player => player;
    public Vector3 ArenaCenter => arenaCenter;
    public Vector3 ArenaSize => arenaSize;
    public IObjectPoolService Pool => pool;
    public BossPhaseData CurrentPhase =>
        data != null && data.phases != null && phaseIndex < data.phases.Length ? data.phases[phaseIndex] : null;
    public BossAttackRun CurrentAttack { get; set; }
    public int PhaseIndex => phaseIndex;
    public event Action<int> PhaseChanged;
    /// <summary>Raised when the intro begins (the boss starts its entrance).</summary>
    public event Action IntroStarted;
    /// <summary>Raised once when the intro ends and the boss starts attacking.</summary>
    public event Action IntroFinished;
    /// <summary>True once the intro has ended.</summary>
    public bool IntroDone { get; private set; }
    /// <summary>True while the intro state is running.</summary>
    public bool InIntro => !IntroDone && stateMachine.Current is BossIntroductionState;
    /// <summary>Seconds left in the intro (0 when not in the intro).</summary>
    public float IntroRemaining => InIntro ? ((BossIntroductionState)stateMachine.Current).Remaining : 0f;

    // VContainer calls this after creation.
    /// <summary>Receives the services the boss needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool, PickupSpawner pickupSpawner,
        IEncounterEvents encounterEvents)
    {
        this.timeManager = timeManager;
        this.pool = pool;
        this.pickupSpawner = pickupSpawner;
        this.encounterEvents = encounterEvents;
    }

    /// <summary>Validates setup, subscribes to events and starts the introduction state.</summary>
    private void Start()
    {
        if (data == null || health == null || data.phases == null || data.phases.Length == 0)
            throw new InvalidOperationException($"{nameof(BossController)} requires boss data, health, and phases.");
        if (telegraphPrefab == null)
            Debug.LogWarning($"{nameof(BossController)} has no telegraph prefab; attack warnings will not be shown.", this);
        SetShieldVisible(false);
        if (pool != null)
            fader = new PooledFadeOut(pool, hazardFadeDuration);
        health.Damaged += OnDamaged;
        health.Died += OnDied;
        encounterEvents.PlayerDefeated += OnPlayerDied;
        timeManager.RegisterFrame(this);
        // State changes apply on the next Tick, so protect the boss now rather than a frame later.
        health.IsInvulnerable = true;
        ChangeState(new BossIntroductionState(this));
    }

    /// <summary>Unsubscribes from events and the tick manager.</summary>
    private void OnDestroy()
    {
        if (timeManager != null) timeManager.UnregisterFrame(this);
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
        if (encounterEvents != null)
            encounterEvents.PlayerDefeated -= OnPlayerDied;
    }

    /// <summary>Applies any pending state change, ticks the current state and the telegraphs.</summary>
    public void Tick(float deltaTime)
    {
        stateMachine.Tick(deltaTime);
        for (var i = 0; i < telegraphs.Count; i++)
            if (telegraphs[i] != null)
                telegraphs[i].Tick(deltaTime);
        fader?.Tick(deltaTime);
        currentStatusDebug = stateMachine.Current?.GetType().Name;
    }

    /// <summary>Queues a state change for the next tick; ignored once defeated or standing down.</summary>
    public void ChangeState(IBossState next)
    {
        if (!defeated && !standingDown)
            stateMachine.ChangeState(next);
    }

    /// <summary>Plays the hit reaction and enters a new phase when health passes its threshold.</summary>
    private void OnDamaged()
    {
        if (standingDown) return;
        var next = phaseIndex;
        for (var i = phaseIndex + 1; i < data.phases.Length; i++)
            if (health.NormalizedHealth <= data.phases[i].enterAtHealthRatio)
                next = i;
        if (!defeated && anim != null) anim.PlayHit();
        if (next == phaseIndex) return;
        anim.TrySelectAnimator(next);
        phaseIndex = next;
        var phaseHitSfx = LatestPhaseSfx<AudioClip>(s => s.hitSfx, c => c != null, null);
        if (phaseHitSfx != null)
            health.HitSfx = phaseHitSfx;
        pickupSpawner?.OnBossPhaseChanged(phaseIndex);
        PhaseChanged?.Invoke(phaseIndex);
        // Block further hits immediately: the transition state only enters on the next Tick, and other
        // projectiles landing this frame would otherwise carry damage past the threshold (or skip a phase).
        health.IsInvulnerable = data.invulnerableDuringTransition;
        if (!defeated)
            FadeOutAttacks();
        ChangeState(new BossPhaseTransitionState(this));
    }

    /// <summary>Starts fading every hazard and warning out; must run before the next state clears them.</summary>
    private void FadeOutAttacks()
    {
        ClearHazards();
        ClearTelegraphs(true);
    }

    /// <summary>Makes the boss stand down when the player dies.</summary>
    private void OnPlayerDied()
    {
        // Stop attacking while the player's death animation plays.
        if (defeated || standingDown) return;
        standingDown = true;
        FadeOutAttacks();
        // Bypasses the ChangeState guard on purpose: this is the final state.
        stateMachine.ChangeState(new BossStandDownState(this));
    }

    /// <summary>Starts the defeated state when the boss dies.</summary>
    private void OnDied()
    {
        defeated = true;
        FadeOutAttacks();
        if (anim != null) anim.PlayDeath();
        PlaySfx(LatestPhaseSfx(s => s.deathSfx, c => c != null, deathSfx));
        // Bypasses the ChangeState guard on purpose: this is the final state.
        stateMachine.ChangeState(new BossDefeatedState(this));
    }

    /// <summary>Plays a random attack sound for the current phase, with a cooldown.</summary>
    public void PlayAttackSfx()
    {
        if (Time.time < nextAttackSfxTime) return;
        var clips = LatestPhaseSfx(s => s.attackSfx, c => c is { Length: > 0 }, attackSfx);
        if (clips == null || clips.Length == 0) return;
        PlaySfx(clips[UnityEngine.Random.Range(0, clips.Length)]);
        nextAttackSfxTime = Time.time + attackSfxCooldown;
    }

    /// <summary>The sound set from the latest phase that has one, or the fallback.</summary>
    private T LatestPhaseSfx<T>(Func<PhaseSfx, T> pick, Predicate<T> isSet, T fallback)
    {
        if (phaseSfx != null)
            for (var i = Mathf.Min(phaseIndex, phaseSfx.Length - 1); i >= 0; i--)
                if (isSet(pick(phaseSfx[i])))
                    return pick(phaseSfx[i]);
        return fallback;
    }

    /// <summary>Plays a one-shot sound from the boss.</summary>
    public void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    /// <summary>Fires a hazard projectile and keeps track of it.</summary>
    public ProjectileBase FireHazard(ProjectileAttackData attack, Vector3 position, Quaternion rotation)
    {
        PruneHazards();
        if (pool == null || attack == null)
            return null;
        var hazard = pool.FireProjectile(attack, position, rotation, Faction.Enemy);
        hazards.Add(hazard);
        return hazard;
    }

    /// <summary>Spawns a non-projectile hazard from the pool and keeps track of it.</summary>
    public T SpawnHazard<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        PruneHazards();
        if (pool == null || prefab == null)
            return null;
        var hazard = pool.Spawn(prefab, position, rotation);
        hazards.Add(hazard);
        return hazard;
    }

    /// <summary>Forgets hazards that already returned to the pool on their own (lifetime ended, hit, ...).</summary>
    private void PruneHazards() => hazards.RemoveAll(h => h == null || !h.gameObject.activeSelf);

    /// <summary>Despawns one hazard.</summary>
    public void DespawnHazard(Component hazard)
    {
        if (hazard == null)
            return;
        hazards.Remove(hazard);
        if (hazard.gameObject.activeSelf)
            pool.Despawn(hazard);
    }

    /// <summary>Fades out all active hazards: they stop hurting at once and return to the pool when faded.</summary>
    public void ClearHazards()
    {
        foreach (var hazard in hazards)
            if (hazard != null && hazard.gameObject.activeSelf)
                Remove(hazard, true);
        hazards.Clear();
    }

    /// <summary>Shows a warning area from the pool.</summary>
    public BossTelegraph ShowTelegraph(Vector3 center, Vector3 size, float duration, BossTelegraph prefab = null)
    {
        var source = prefab != null ? prefab : telegraphPrefab;
        if (pool == null || source == null)
            return null;
        var telegraph = pool.Spawn(source, center, Quaternion.identity);
        telegraph.Show(center, size, duration);
        telegraphs.Add(telegraph);
        return telegraph;
    }

    /// <summary>Removes all telegraphs, at once or with a fade (e.g. on death or a phase change).</summary>
    public void ClearTelegraphs(bool fade = false)
    {
        foreach (var telegraph in telegraphs)
            if (telegraph != null && telegraph.gameObject.activeSelf)
                Remove(telegraph, fade);
        telegraphs.Clear();
    }

    /// <summary>Returns a pooled object at once, or hands it to the fader.</summary>
    private void Remove(Component instance, bool fade)
    {
        if (fade && fader != null)
            fader.Begin(instance);
        else
            pool.Despawn(instance);
    }

    /// <summary>Shows or hides the shield; its particles are frozen once it has opened so it stays steady.</summary>
    public void SetShieldVisible(bool visible)
    {
        if (invulnerableShield == null)
            return;
        var wasVisible = invulnerableShield.activeSelf;
        if (shieldHold != null)
        {
            StopCoroutine(shieldHold);
            shieldHold = null;
        }
        invulnerableShield.SetActive(visible);
        if (!visible || wasVisible)
            return;

        // Restart so a shield frozen earlier opens fresh, then hold it once open.
        var systems = invulnerableShield.GetComponentsInChildren<ParticleSystem>();
        foreach (var system in systems)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.Play(false);
        }
        if (shieldHoldAfter > 0f && isActiveAndEnabled)
            shieldHold = StartCoroutine(HoldShield(systems));
    }

    /// <summary>Raises <see cref="IntroStarted"/>.</summary>
    public void NotifyIntroStarted()
    {
        PlaySfx(introSfx);
        IntroStarted?.Invoke();
    }

    /// <summary>Skips the rest of the intro: jumps the entrance animation to its end and starts the fight.</summary>
    public void SkipIntro()
    {
        if (!InIntro) return;
        if (anim != null) anim.SkipIntro();
        if (sfxSource != null) sfxSource.Stop();
        ((BossIntroductionState)stateMachine.Current).Finish();
    }

    /// <summary>Marks the intro as over and raises <see cref="IntroFinished"/> (once).</summary>
    public void NotifyIntroFinished()
    {
        if (IntroDone) return;
        IntroDone = true;
        IntroFinished?.Invoke();
    }

    /// <summary>Freezes the shield's particles once the open effect has played.</summary>
    private System.Collections.IEnumerator HoldShield(ParticleSystem[] systems)
    {
        yield return new WaitForSeconds(shieldHoldAfter);
        foreach (var system in systems)
            if (system != null)
                system.Pause(false);
        shieldHold = null;
    }

    /// <summary>Draws the arena box and the current attack's gizmos in the Scene view.</summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(arenaCenter, arenaSize);
        CurrentAttack?.DrawGizmos();
    }
}
