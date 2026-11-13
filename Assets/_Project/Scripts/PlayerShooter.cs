using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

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

    [Inject]
    public void Construct(IObjectPoolService pool)
    {
        this.pool = pool;
    }

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        if (playerController != null)
        {
            attackAction = playerController.Config.InputActions.ShootAction;
        }
    }

    private void OnEnable()
    {
        if (attackAction == null)
            return;

        attackAction.action.started += OnPress;
        attackAction.action.canceled += OnRelease;
        attackAction.action.Enable();
    }

    private void OnDisable()
    {
        if (attackAction == null)
            return;

        attackAction.action.started -= OnPress;
        attackAction.action.canceled -= OnRelease;
        attackAction.action.Disable();
        isPressed = false;
    }

    private void OnPress(InputAction.CallbackContext context)
    {
        playerController?.InterruptRecovery();

        pressTime = Time.time;
        isPressed = true;
    }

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
