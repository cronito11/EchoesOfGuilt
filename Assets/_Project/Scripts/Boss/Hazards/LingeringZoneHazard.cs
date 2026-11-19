/*
 * Program:        Echoes of Guilt
 * File:           LingeringZoneHazard.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    Pooled hazard zone that slows and drains the sanity of hostile targets standing in it.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add Level2 boss attacks
 *   2026-11-19  Chiayi Lin     Stop draining and slowing while fading out
 */
using System.Collections.Generic;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - [Inject] gives each pooled zone its TimeManager and pool.
using VContainer;

/// <summary>
/// A zone that stays on the arena for a while: hostile targets inside are slowed and lose sanity in steps.
/// Unlike a projectile it never "hits" once; its effect lasts as long as the target stays inside.
/// Needs a trigger collider (plus a kinematic Rigidbody so the pool can move it cheaply).
/// </summary>
[RequireComponent(typeof(Collider))]
public sealed class LingeringZoneHazard : MonoBehaviour, IPoolable, IFrameTick, IFadeOutHandler
{
    [SerializeField] private Faction faction = Faction.Enemy;

    // A target can have several colliders, so count overlaps and react only to the first enter / last exit.
    private readonly Dictionary<IDamageable, int> overlaps = new();
    private readonly List<IDamageable> targets = new();
    private TimeManager timeManager;
    private IObjectPoolService pool;
    private LingeringZoneSettings settings = LingeringZoneSettings.Default;
    private float remaining;
    private float tickTimer;
    private bool isActive;

    // VContainer calls this method when the pool creates the zone.
    /// <summary>Receives the services this zone needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool)
    {
        this.timeManager = timeManager;
        this.pool = pool;
    }

    /// <summary>Starts the zone with its settings and fits it to the region.</summary>
    public void Begin(LingeringZoneSettings zoneSettings, Vector3 size)
    {
        settings = zoneSettings;
        remaining = settings.duration;
        tickTimer = settings.tickInterval;
        this.ApplySize(size);
        isActive = true;
    }

    /// <summary>Starts ticking when taken from the pool.</summary>
    public void OnSpawned()
    {
        ReleaseAll();
        timeManager.RegisterFrame(this);
    }

    /// <summary>Stops ticking and removes its slow from everyone (no exit event fires on deactivation).</summary>
    public void OnDespawned()
    {
        isActive = false;
        timeManager.UnregisterFrame(this);
        ReleaseAll();
    }

    /// <summary>Stops draining and removes its slow; the fader turns the collider off, so no exit event fires.</summary>
    public void BeginFadeOut()
    {
        isActive = false;
        ReleaseAll();
    }

    /// <summary>Nothing to animate; the zone's particles are faded by the fader.</summary>
    public void TickFadeOut(float progress) { }

    /// <summary>Counts down the lifetime and drains sanity from targets inside every tick interval.</summary>
    public void Tick(float deltaTime)
    {
        if (!isActive)
            return;

        remaining -= deltaTime;
        if (remaining <= 0f)
        {
            Despawn();
            return;
        }

        tickTimer -= deltaTime;
        if (tickTimer > 0f)
            return;
        tickTimer += settings.tickInterval;

        var amount = settings.sanityPerSecond * settings.tickInterval;
        // Copy: draining can kill the target, and death listeners may change what overlaps this zone.
        foreach (var target in targets.ToArray())
            if (!target.IsInvulnerable && target is ISanityModifiable sanity)
                sanity.DrainSanity(amount);
    }

    /// <summary>Starts affecting a hostile target when its first collider enters.</summary>
    private void OnTriggerEnter(Collider other)
    {
        if (!isActive)
            return;
        var target = other.GetComponentInParent<IDamageable>();
        if (target == null || !FactionRules.IsHostile(faction, target.Faction))
            return;

        overlaps.TryGetValue(target, out var count);
        overlaps[target] = count + 1;
        if (count > 0)
            return;
        targets.Add(target);
        if (target is IMovementModifiable movement)
            movement.AddSpeedModifier(this, settings.slowMultiplier);
    }

    /// <summary>Stops affecting a target when its last collider leaves.</summary>
    private void OnTriggerExit(Collider other)
    {
        var target = other.GetComponentInParent<IDamageable>();
        if (target == null || !overlaps.TryGetValue(target, out var count))
            return;
        if (count > 1)
        {
            overlaps[target] = count - 1;
            return;
        }
        Release(target);
    }

    /// <summary>Removes the slow from one target and forgets it.</summary>
    private void Release(IDamageable target)
    {
        overlaps.Remove(target);
        targets.Remove(target);
        // The target may have been destroyed (Unity null) while inside.
        if (target is IMovementModifiable movement && !(target is Object unityObject && unityObject == null))
            movement.RemoveSpeedModifier(this);
    }

    /// <summary>Removes the slow from every target inside.</summary>
    private void ReleaseAll()
    {
        for (var i = targets.Count - 1; i >= 0; i--)
            Release(targets[i]);
        overlaps.Clear();
        targets.Clear();
    }

    /// <summary>Returns the zone to the pool (only once).</summary>
    private void Despawn()
    {
        if (!isActive)
            return;
        isActive = false;
        pool.Despawn(this);
    }
}
