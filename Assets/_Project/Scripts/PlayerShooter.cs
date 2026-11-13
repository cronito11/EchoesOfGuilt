/*
 * Program:        Echoes of Guilt
 * File:           PlayerShooter.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-12
 * Description:    Player shooting: tap for a normal shot, hold for a charged shot, with per-attack cooldowns.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin                  Add attack
 *   2026-11-05  Ernest Kukurudziak          change jumping, add dash
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-12  Yu-Hsuan Chen               Add player animations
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
    [SerializeField] private Faction faction = Faction.Player;

    private PlayerController playerController;
    private InputActionReference attackAction;

    private readonly Dictionary<ProjectileAttackData, float> nextFireTime = new();
    private IObjectPoolService pool;
    private float pressTime;
    private bool isPressed;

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
            return;

        attackAction.action.started -= OnPress;
        attackAction.action.canceled -= OnRelease;
        attackAction.action.Disable();
        isPressed = false;
    }

    /// <summary>Starts charging when the button is pressed.</summary>
    private void OnPress(InputAction.CallbackContext context)
    {
        playerController?.InterruptRecovery();

        pressTime = Time.time;
        isPressed = true;
    }

    /// <summary>Fires a normal or charged shot on release, if its cooldown is ready.</summary>
    private void OnRelease(InputAction.CallbackContext context)
    {
        if (!isPressed)
            return;

        isPressed = false;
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
            pool.FireProjectile(attack, firePoint.position, firePoint.rotation, faction);
            nextFireTime[attack] = Time.time + Mathf.Max(0f, attack.cooldown);
            Fired?.Invoke();
        }
    }
}
