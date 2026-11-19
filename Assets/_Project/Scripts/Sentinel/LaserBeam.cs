/*
 * Program:        Echoes of Guilt
 * File:           LaserBeam.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    A raycast laser drawn with a LineRenderer: charges (aim line), fires (damage), stops.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-19  Chiayi Lin     Add optional fire VFX that replaces the thick line while firing
 *   2026-11-19  Chiayi Lin     Add FadeOut so the beam fades instead of vanishing when the encounter ends
 *   2026-11-19  Chiayi Lin     Fade the fire VFX's particle alpha instead of only stopping emission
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
        Firing,
        Fading
    }

    [SerializeField] private LineRenderer line;
    [Tooltip("Where the beam starts. Empty = this object.")]
    [SerializeField] private Transform origin;
    [SerializeField] private Faction faction = Faction.Enemy;
    [Tooltip("Layers the beam stops at: obstacles and targets (e.g. Ground + Player).")]
    [SerializeField] private LayerMask hitMask;
    [SerializeField] private Color chargeColor = new(1f, 0.3f, 0.3f, 0.5f);
    [SerializeField] private Color fireColor = new(1f, 0.1f, 0.1f, 1f);
    [Header("Fire VFX (optional)")]
    [Tooltip("Plays while firing instead of the thick line (the charge line stays). Empty = use the line.")]
    [SerializeField] private ParticleSystem fireVfx;
    [Tooltip("The VFX's local axis the bolt travels along (vfx_Lightning_02 strikes along -Y).")]
    [SerializeField] private Vector3 fireVfxAxis = Vector3.down;
    [Tooltip("Seconds FadeOut takes to fade the line away (no damage meanwhile).")]
    [SerializeField, Min(0.01f)] private float fadeOutDuration = 0.6f;

    private LaserSettings settings = LaserSettings.Default;
    private ParticleFade vfxFade;
    private float fadeElapsed;
    private Color fadeStartColor;
    private BeamMode mode;
    private Vector3 direction = Vector3.right;
    private IDamageable lastTarget;
    private float hitTimer;

    /// <summary>World position the beam starts from.</summary>
    public Vector3 Origin => origin != null ? origin.position : transform.position;
    public bool IsFiring => mode == BeamMode.Firing;
    /// <summary>True while <see cref="FadeOut"/> is fading the beam away.</summary>
    public bool IsFading => mode == BeamMode.Fading;

    /// <summary>Finds the line if it was not assigned and hides the beam until it is used.</summary>
    private void Awake()
    {
        if (line == null)
            line = GetComponent<LineRenderer>();
        if (line == null)
            Debug.LogWarning($"{nameof(LaserBeam)} has no LineRenderer; the beam still hits but is invisible.", this);
        if (fireVfx != null)
            vfxFade = new ParticleFade(fireVfx.GetComponentsInChildren<ParticleSystem>(true));
        SetVisible(false);
        StopVfx();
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
        if (fireVfx != null)
        {
            // The VFX replaces the thick line; the hit test in Tick is unchanged.
            SetVisible(false);
            OrientVfx();
            vfxFade?.Restore(); // a fade cut short by firing again must not leave the bolt see-through
            fireVfx.Play(true);
            return;
        }
        SetStyle(settings.fireWidth, fireColor);
        SetVisible(true);
    }

    /// <summary>Turns the beam off.</summary>
    public void Stop()
    {
        mode = BeamMode.Off;
        lastTarget = null;
        SetVisible(false);
        StopVfx();
    }

    /// <summary>
    /// Stops hurting at once and fades out over <see cref="fadeOutDuration"/>: the line's alpha goes down and
    /// the VFX keeps playing while its particles fade. Charging or firing again cancels the fade.
    /// </summary>
    public void FadeOut()
    {
        if (mode == BeamMode.Off || mode == BeamMode.Fading)
            return;
        mode = BeamMode.Fading;
        lastTarget = null;
        fadeElapsed = 0f;
        fadeStartColor = line != null ? line.startColor : Color.clear;
    }

    /// <summary>Casts the beam, updates the line and applies damage while firing.</summary>
    public void Tick(float deltaTime)
    {
        if (mode == BeamMode.Off)
            return;
        if (mode == BeamMode.Fading)
        {
            TickFade(deltaTime);
            return;
        }

        var start = Origin;
        var hasHit = Physics.Raycast(start, direction, out var hit, settings.range, hitMask,
            QueryTriggerInteraction.Ignore);
        var end = hasHit ? hit.point : start + direction * settings.range;
        if (line != null && line.enabled)
        {
            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }

        if (mode != BeamMode.Firing)
            return;
        if (fireVfx != null)
            OrientVfx();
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

    /// <summary>Fades the line's alpha to zero (it stays where it was), then turns the beam off.</summary>
    private void TickFade(float deltaTime)
    {
        fadeElapsed += deltaTime;
        var progress = Mathf.Clamp01(fadeElapsed / fadeOutDuration);
        if (line != null)
        {
            var color = fadeStartColor;
            color.a *= 1f - progress;
            line.startColor = color;
            line.endColor = color;
        }
        vfxFade?.SetAlpha(1f - progress);
        if (progress < 1f)
            return;
        mode = BeamMode.Off;
        SetVisible(false);
        StopVfx();
    }

    /// <summary>Puts the fire VFX at the beam origin with its bolt axis along the beam direction.</summary>
    private void OrientVfx()
    {
        var vfxTransform = fireVfx.transform;
        vfxTransform.position = Origin;
        vfxTransform.rotation = Quaternion.FromToRotation(fireVfxAxis, direction);
    }

    /// <summary>Stops the fire VFX and clears its particles at once.</summary>
    private void StopVfx()
    {
        if (fireVfx != null)
            fireVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        vfxFade?.Restore();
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
