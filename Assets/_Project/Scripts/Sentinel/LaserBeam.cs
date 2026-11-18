/*
 * Program:        Echoes of Guilt
 * File:           LaserBeam.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-17
 * Description:    A raycast laser drawn with a LineRenderer: charges (aim line), fires (damage), stops.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 */
using UnityEngine;

/// <summary>
/// Only the beam itself: where it points, how it is drawn and what it hits. The beam stops at the first
/// obstacle or target. While firing it damages a hostile target every hit interval, skipping invulnerable
/// targets (so dashing through the beam is safe). Ticked by its owner.
/// </summary>
public sealed class LaserBeam : MonoBehaviour
{
    private enum BeamMode
    {
        Off,
        Charging,
        Firing
    }

    [SerializeField] private LineRenderer line;
    [Tooltip("Where the beam starts. Empty = this object.")]
    [SerializeField] private Transform origin;
    [SerializeField] private Faction faction = Faction.Enemy;
    [Tooltip("Layers the beam stops at: obstacles and targets (e.g. Ground + Player).")]
    [SerializeField] private LayerMask hitMask;
    [SerializeField] private Color chargeColor = new(1f, 0.3f, 0.3f, 0.5f);
    [SerializeField] private Color fireColor = new(1f, 0.1f, 0.1f, 1f);

    private LaserSettings settings = LaserSettings.Default;
    private BeamMode mode;
    private Vector3 direction = Vector3.right;
    private IDamageable lastTarget;
    private float hitTimer;

    /// <summary>World position the beam starts from.</summary>
    public Vector3 Origin => origin != null ? origin.position : transform.position;
    public bool IsFiring => mode == BeamMode.Firing;

    /// <summary>Finds the line if it was not assigned and hides the beam until it is used.</summary>
    private void Awake()
    {
        if (line == null)
            line = GetComponent<LineRenderer>();
        if (line == null)
            Debug.LogWarning($"{nameof(LaserBeam)} has no LineRenderer; the beam still hits but is invisible.", this);
        SetVisible(false);
    }

    /// <summary>Shows the thin aiming line.</summary>
    public void BeginCharge(LaserSettings laserSettings)
    {
        settings = laserSettings;
        mode = BeamMode.Charging;
        SetStyle(settings.chargeWidth, chargeColor);
        SetVisible(true);
    }

    /// <summary>Points the beam toward a world point (on the XY plane).</summary>
    public void AimAt(Vector3 point)
    {
        var toPoint = point - Origin;
        toPoint.z = 0f;
        if (toPoint.sqrMagnitude > 0.000001f)
            direction = toPoint.normalized;
    }

    /// <summary>Switches to the damaging beam in the current direction.</summary>
    public void Fire()
    {
        mode = BeamMode.Firing;
        lastTarget = null;
        hitTimer = 0f;
        SetStyle(settings.fireWidth, fireColor);
        SetVisible(true);
    }

    /// <summary>Turns the beam off.</summary>
    public void Stop()
    {
        mode = BeamMode.Off;
        lastTarget = null;
        SetVisible(false);
    }

    /// <summary>Casts the beam, updates the line and applies damage while firing.</summary>
    public void Tick(float deltaTime)
    {
        if (mode == BeamMode.Off)
            return;

        var start = Origin;
        var hasHit = Physics.Raycast(start, direction, out var hit, settings.range, hitMask,
            QueryTriggerInteraction.Ignore);
        var end = hasHit ? hit.point : start + direction * settings.range;
        if (line != null)
        {
            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }

        if (mode != BeamMode.Firing)
            return;
        var target = hasHit ? hit.collider.GetComponentInParent<IDamageable>() : null;
        ApplyHit(target, deltaTime);
    }

    /// <summary>Damages a hostile target in the beam once per hit interval.</summary>
    private void ApplyHit(IDamageable target, float deltaTime)
    {
        if (target == null || !FactionRules.IsHostile(faction, target.Faction))
        {
            lastTarget = null;
            return;
        }

        // A new target is hit at once; the same target again only after the interval.
        if (target != lastTarget)
        {
            lastTarget = target;
            hitTimer = 0f;
        }
        hitTimer -= deltaTime;
        if (hitTimer > 0f || target.IsInvulnerable)
            return;
        hitTimer = settings.hitInterval;

        if (settings.damage > 0f)
            target.TakeDamage(settings.damage);
        if (settings.sanityDamage > 0f && target is ISanityModifiable sanity)
            sanity.DrainSanity(settings.sanityDamage);
    }

    /// <summary>Sets the line's width and colour.</summary>
    private void SetStyle(float width, Color color)
    {
        if (line == null) return;
        line.widthMultiplier = width;
        line.startColor = color;
        line.endColor = color;
    }

    /// <summary>Shows or hides the line.</summary>
    private void SetVisible(bool visible)
    {
        if (line == null) return;
        line.positionCount = 2;
        line.enabled = visible;
    }
}
