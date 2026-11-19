/*
 * Program:        Echoes of Guilt
 * File:           PooledFadeOut.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    Fades pooled objects out (no damage, particles fade) before returning them to the pool.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-19  Chiayi Lin     Fade attacks out on player death, boss death and phase change
 *   2026-11-19  Chiayi Lin     Fade particle alpha instead of only stopping emission
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Soft despawn for pooled objects. On <see cref="Begin"/> it turns the colliders off (no more hits) and tells
/// every <see cref="IFadeOutHandler"/>. The particles keep playing while their alpha goes to zero over the fade
/// time (see <see cref="ParticleFade"/>). Then it clears the particles, restores their colours and colliders,
/// and returns the object to the pool. Ticked by its owner.
/// </summary>
public sealed class PooledFadeOut
{
    private sealed class Entry
    {
        public Component Instance;
        public ParticleSystem[] Systems;
        public ParticleFade Fade;
        public IFadeOutHandler[] Handlers;
        public List<Collider> DisabledColliders;
        public float Elapsed;
    }

    private readonly List<Entry> entries = new();
    private readonly IObjectPoolService pool;
    private readonly float fadeDuration;

    /// <summary>Creates a fader that returns objects to the given pool.</summary>
    public PooledFadeOut(IObjectPoolService pool, float fadeDuration)
    {
        this.pool = pool;
        this.fadeDuration = Mathf.Max(0.01f, fadeDuration);
    }

    /// <summary>Starts fading an active pooled object out. Ignored if it is already fading.</summary>
    public void Begin(Component instance)
    {
        if (instance == null || !instance.gameObject.activeSelf || IsFading(instance))
            return;

        var colliders = new List<Collider>();
        foreach (var collider in instance.GetComponentsInChildren<Collider>())
        {
            if (!collider.enabled)
                continue;
            collider.enabled = false;
            colliders.Add(collider);
        }

        var handlers = instance.GetComponentsInChildren<IFadeOutHandler>();
        foreach (var handler in handlers)
            handler.BeginFadeOut();

        var systems = instance.GetComponentsInChildren<ParticleSystem>();
        entries.Add(new Entry
        {
            Instance = instance,
            Systems = systems,
            Fade = new ParticleFade(systems),
            Handlers = handlers,
            DisabledColliders = colliders,
        });
    }

    /// <summary>Advances every fade and despawns the ones that are done.</summary>
    public void Tick(float deltaTime)
    {
        for (var i = entries.Count - 1; i >= 0; i--)
        {
            var entry = entries[i];
            // Already returned to the pool some other way: just put its colours and colliders back.
            if (entry.Instance == null || !entry.Instance.gameObject.activeSelf)
            {
                entry.Fade.Restore();
                RestoreColliders(entry);
                entries.RemoveAt(i);
                continue;
            }

            entry.Elapsed += deltaTime;
            var progress = Mathf.Clamp01(entry.Elapsed / fadeDuration);
            entry.Fade.SetAlpha(1f - progress);
            foreach (var handler in entry.Handlers)
                handler.TickFadeOut(progress);
            if (progress < 1f)
                continue;

            entries.RemoveAt(i);
            foreach (var system in entry.Systems)
                if (system != null)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Fade.Restore();
            RestoreColliders(entry);
            pool.Despawn(entry.Instance);
        }
    }

    /// <summary>True while the object is fading out.</summary>
    public bool IsFading(Component instance)
    {
        foreach (var entry in entries)
            if (entry.Instance == instance)
                return true;
        return false;
    }

    /// <summary>Turns back on the colliders the fade turned off, so the pooled object works when reused.</summary>
    private static void RestoreColliders(Entry entry)
    {
        foreach (var collider in entry.DisabledColliders)
            if (collider != null)
                collider.enabled = true;
    }
}
