/*
 * Program:        Echoes of Guilt
 * File:           PlayerShooter.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    Player shooting: tap for a normal shot, hold for a charged shot, with per-attack cooldowns.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin                  Add attack
 *   2026-11-05  Ernest Kukurudziak          change jumping, add dash
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-12  Yu-Hsuan Chen               Add player animations
 *   2026-11-18  Chiayi Lin                  Add charging VFX and Boss2 GraspingShadows and RestrictingChains VFX
 *   2026-11-19  Yu-Hsuan Chen               No shooting during the boss intro
 *   2026-11-30  Yu-Hsuan Chen               Shoot in the player's facing direction
 *   2026-12-02  Siying Li                   Attack sounds (quick attack, charging, charged release)
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
// External code: VContainer (hadashiA, MIT) - injects the object pool.
using VContainer;

/// <summary>Player shooting: tap for a normal shot, hold and release for a charged shot.</summary>
public sealed class PlayerShooter : MonoBehaviour
{
    [SerializeField] private WeaponData weapon;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform chargingVfx;
    [SerializeField, Min(0f)] private float chargingVfxMinHoldTime = 0.1f;
    [Header("Charging VFX Hold")]
    [Tooltip("System whose particles stop aging (keep their size) while held. Empty = the active system with the longest lifetime.")]
    [SerializeField] private ParticleSystem chargingHoldSystem;
    [Tooltip("Point in the hold system's particle lifetime (0-1) where it stops aging. " +
             "Higher = bigger and whiter ring; it starts fading after ~0.81.")]
    [SerializeField, Range(0f, 1f)] private float chargingVfxHoldNormalizedTime = 0.85f;
    [Tooltip("Scales the ring once it reaches the hold point.")]
    [SerializeField, Min(0f)] private float chargingVfxHoldSizeMultiplier = 1f;
    [Tooltip("How much the held ring breathes in and out (0.1 = ±10%).")]
    [SerializeField, Min(0f)] private float chargingVfxPulseAmount = 0.1f;
    [Tooltip("Breathing speed of the held ring, in pulses per second.")]
    [SerializeField, Min(0f)] private float chargingVfxPulseSpeed = 3f;
    [Tooltip("How often the other systems (shrinking ring, sparks) burst again while held.")]
    [SerializeField, Min(0.02f)] private float chargingVfxRepeatInterval = 0.25f;
    [SerializeField] private Faction faction = Faction.Player;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource chargingSource;
    [SerializeField] private AudioClip quickAttackSound;
    [SerializeField] private AudioClip chargingSound;
    [SerializeField] private AudioClip chargedReleaseSound;

    private PlayerController playerController;
    private InputActionReference attackAction;

    private readonly Dictionary<ProjectileAttackData, float> nextFireTime = new();
    private IObjectPoolService pool;
    private float pressTime;
    private bool isPressed;
    private bool chargingVfxActive;
    private bool chargingSoundActive;
    private bool chargingVfxHolding;
    private float chargingVfxHoldStartTime;
    private ParticleSystem.Particle[] holdParticles = new ParticleSystem.Particle[8];
    private float[] holdBaseSizes = new float[8];

    public bool IsCharging => isPressed;
    public event System.Action Fired;

    public float ChargeProgress
    {
        get
        {
            if (!isPressed || weapon == null || weapon.chargeThreshold <= 0f)
                return 0f;
            return Mathf.Clamp01((Time.time - pressTime) / weapon.chargeThreshold);
        }
    }

    /// <summary>Starts the charging effect and sound once the button has been held long enough.</summary>
    private void Update()
    {
        if (!isPressed)
            return;

        if (Time.time - pressTime < chargingVfxMinHoldTime)
            return;

        if (!chargingVfxActive)
            PlayChargingVfx();
        if (!chargingSoundActive)
            PlayChargingSound();
    }

    /// <summary>Warns if the shot and charging sounds share one AudioSource.</summary>
    private void OnValidate()
    {
        if (sfxSource != null && sfxSource == chargingSource)
            Debug.LogWarning($"{name}: Sfx Source and Charging Source are the same AudioSource, so every press cuts " +
                             "off the last shot sound. Assign a separate AudioSource to each.", this);
    }

    /// <summary>Keeps the held charging particles frozen after the particle update.</summary>
    // Runs after the particle simulation so the age clamp and pulse are what gets rendered.
    private void LateUpdate()
    {
        if (chargingVfxActive)
            HoldChargingParticles();
    }

    // VContainer calls this after creation.
    /// <summary>Receives the object pool.</summary>
    [Inject]
    public void Construct(IObjectPoolService pool)
    {
        this.pool = pool;
    }

    /// <summary>Gets the shoot action from the player config.</summary>
    void Awake()
    {
        StopChargingVfx();
        ConfigureChargingVfx();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        StopChargingSound();
        playerController = GetComponent<PlayerController>();
        if (playerController != null)
        {
            attackAction = playerController.Config.InputActions.ShootAction;
        }
    }

    /// <summary>Subscribes to the shoot action.</summary>
    private void OnEnable()
    {
        if (attackAction == null)
            return;

        attackAction.action.started += OnPress;
        attackAction.action.canceled += OnRelease;
        attackAction.action.Enable();
    }

    /// <summary>Unsubscribes from the shoot action.</summary>
    private void OnDisable()
    {
        if (attackAction == null)
        {
            StopChargingVfx();
            StopChargingSound();
            isPressed = false;
            return;
        }

        attackAction.action.started -= OnPress;
        attackAction.action.canceled -= OnRelease;
        attackAction.action.Disable();
        StopChargingVfx();
        StopChargingSound();
        isPressed = false;
    }

    /// <summary>Starts charging when the button is pressed.</summary>
    private void OnPress(InputAction.CallbackContext context)
    {
        // No shooting during the boss intro.
        if (playerController != null && !playerController.CanAct)
            return;
        playerController?.InterruptRecovery();

        pressTime = Time.time;
        isPressed = true;
        StopChargingVfx();
        StopChargingSound();
    }

    /// <summary>Fires a normal or charged shot on release, if its cooldown is ready.</summary>
    private void OnRelease(InputAction.CallbackContext context)
    {
        if (!isPressed)
            return;

        isPressed = false;
        StopChargingVfx();
        StopChargingSound();
        // A charge started before a panic challenge must not fire during it.
        if (playerController != null && !playerController.CanAct)
            return;
        if (weapon == null || firePoint == null)
            return;

        var attack = Time.time - pressTime >= weapon.chargeThreshold
            ? weapon.chargedAttack
            : weapon.normalAttack;
        if (attack == null || pool == null)
            return;

        if (!nextFireTime.TryGetValue(attack, out var nextTime) || Time.time >= nextTime)
        {
            playerController?.InterruptRecovery();
            // Projectiles travel in the player's facing direction.
            var rotation = firePoint.rotation;
            if (playerController != null && playerController.FacingDirection < 0f)
                rotation = Quaternion.AngleAxis(180f, Vector3.up) * rotation;
            pool.FireProjectile(attack, firePoint.position, rotation, faction);
            nextFireTime[attack] = Time.time + Mathf.Max(0f, attack.cooldown);
            PlayShotSound(attack == weapon.chargedAttack ? chargedReleaseSound : quickAttackSound);
            Fired?.Invoke();
        }
    }

    /// <summary>Plays a one-shot attack sound.</summary>
    private void PlayShotSound(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    /// <summary>Starts the looping charging sound.</summary>
    private void PlayChargingSound()
    {
        chargingSoundActive = true;
        if (chargingSource == null || chargingSound == null)
            return;

        chargingSource.clip = chargingSound;
        chargingSource.loop = true;
        chargingSource.Play();
    }

    /// <summary>Stops the charging sound.</summary>
    private void StopChargingSound()
    {
        chargingSoundActive = false;
        if (chargingSource != null)
            chargingSource.Stop();
    }

    /// <summary>Sets the hold system to emit once and every other charge system to loop.</summary>
    private void ConfigureChargingVfx()
    {
        if (chargingVfx == null)
            return;

        var systems = chargingVfx.GetComponentsInChildren<ParticleSystem>(true);

        if (chargingHoldSystem == null)
        {
            var longestLifetime = -1f;
            foreach (var system in systems)
            {
                var lifetime = system.main.startLifetime.constantMax;
                if (system.gameObject.activeSelf && lifetime > longestLifetime)
                {
                    longestLifetime = lifetime;
                    chargingHoldSystem = system;
                }
            }
        }

        foreach (var system in systems)
        {
            var main = system.main;
            if (system == chargingHoldSystem)
            {
                main.loop = false;
                continue;
            }

            main.loop = true;
            main.duration = Mathf.Max(main.startLifetime.constantMax, chargingVfxRepeatInterval);
        }
    }

    /// <summary>Shows the charging effect and plays it from the start.</summary>
    private void PlayChargingVfx()
    {
        if (chargingVfx == null)
            return;

        chargingVfx.gameObject.SetActive(true);
        chargingVfxActive = true;
        chargingVfxHolding = false;

        foreach (var system in chargingVfx.GetComponentsInChildren<ParticleSystem>())
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.Play(false);
        }
    }

    /// <summary>Freezes the charge ring at its hold point and gently pulses its size.</summary>
    private void HoldChargingParticles()
    {
        if (chargingHoldSystem == null)
            return;

        var main = chargingHoldSystem.main;
        if (holdParticles.Length < main.maxParticles)
        {
            holdParticles = new ParticleSystem.Particle[main.maxParticles];
            System.Array.Resize(ref holdBaseSizes, main.maxParticles);
        }

        var count = chargingHoldSystem.GetParticles(holdParticles);
        if (count == 0)
            return;

        var pulse = 1f;
        if (chargingVfxHolding)
        {
            var t = Time.time - chargingVfxHoldStartTime;
            pulse = 1f + chargingVfxPulseAmount * Mathf.Sin(t * chargingVfxPulseSpeed * 2f * Mathf.PI);
        }

        for (var i = 0; i < count; i++)
        {
            var holdAge = holdParticles[i].startLifetime * chargingVfxHoldNormalizedTime;
            var age = holdParticles[i].startLifetime - holdParticles[i].remainingLifetime;
            if (age < holdAge)
                continue;

            if (!chargingVfxHolding)
            {
                chargingVfxHolding = true;
                chargingVfxHoldStartTime = Time.time;
            }

            if (holdBaseSizes[i] <= 0f)
                holdBaseSizes[i] = holdParticles[i].startSize * chargingVfxHoldSizeMultiplier;

            holdParticles[i].remainingLifetime = holdParticles[i].startLifetime - holdAge;
            holdParticles[i].startSize = holdBaseSizes[i] * pulse;
        }

        chargingHoldSystem.SetParticles(holdParticles, count);
    }

    /// <summary>Stops and clears the charging effect.</summary>
    private void StopChargingVfx()
    {
        if (chargingVfx == null)
            return;

        foreach (var system in chargingVfx.GetComponentsInChildren<ParticleSystem>(true))
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        chargingVfxActive = false;
        chargingVfxHolding = false;
        System.Array.Clear(holdBaseSizes, 0, holdBaseSizes.Length);
        chargingVfx.gameObject.SetActive(false);
    }
}
