/*
 * Program:        Echoes of Guilt
 * File:           TimeManager.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-11-12
 * Description:    Central tick manager: drives frame, physics and unscaled updates, time scale and pause.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-10-31  Yu-Hsuan Chen               Add random drop table and pickups
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-12  Ernest Kukurudziak          added Pause Menu
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>Central update loop, so pause and slow motion are controlled in one place.</summary>
public class TimeManager : MonoBehaviour
{
    private readonly HashSet<IFrameTick> frameObservers = new();
    private readonly HashSet<IPhysicsTick> physicsObservers = new();
    private readonly HashSet<IUnscaledFrameTick> unscaledObservers = new();

    // Copies of the observer sets, so observers can register/unregister while being ticked.
    private readonly List<IFrameTick> frameBuffer = new();
    private readonly List<IPhysicsTick> physicsBuffer = new();
    private readonly List<IUnscaledFrameTick> unscaledBuffer = new();

    private float currentScale = 1f;
    private float startScale = 1f;
    private float targetScale = 1f;

    private float transitionElapsed;
    private float transitionDuration;
    private bool isTransitioning;

    public bool IsPaused { get; private set; }
    public float CurrentScale => currentScale;

    /// <summary>Registers an object for per-frame ticks.</summary>
    public void RegisterFrame(IFrameTick observer)
        => frameObservers.Add(observer);

    /// <summary>Unregisters a per-frame object.</summary>
    public void UnregisterFrame(IFrameTick observer)
        => frameObservers.Remove(observer);

    /// <summary>Registers an object for physics ticks.</summary>
    public void RegisterPhysics(IPhysicsTick observer)
        => physicsObservers.Add(observer);

    /// <summary>Unregisters a physics object.</summary>
    public void UnregisterPhysics(IPhysicsTick observer)
        => physicsObservers.Remove(observer);

    /// <summary>Registers an object for unscaled ticks (also run while paused).</summary>
    public void RegisterUnscaled(IUnscaledFrameTick observer)
        => unscaledObservers.Add(observer);

    /// <summary>Unregisters an unscaled object.</summary>
    public void UnregisterUnscaled(IUnscaledFrameTick observer)
        => unscaledObservers.Remove(observer);

    /// <summary>Sets the time scale, instantly or with a smooth transition.</summary>
    public void SetScale(float scale, float transitionDuration = 0f)
    {
        startScale = currentScale;
        targetScale = Mathf.Clamp01(scale);

        this.transitionDuration = Mathf.Max(0f, transitionDuration);
        transitionElapsed = 0f;

        isTransitioning = this.transitionDuration > 0f;

        if (!isTransitioning)
            currentScale = targetScale;

        ApplyScale();
    }

    /// <summary>Pauses or resumes the game.</summary>
    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        ApplyScale();
    }

    /// <summary>Applies the starting time scale.</summary>
    private void Awake()
    {
        ApplyScale();
    }

    /// <summary>Ticks unscaled observers, then (if not paused) frame observers.</summary>
    private void Update()
    {
        float unscaledDeltaTime = Time.unscaledDeltaTime;

        UpdateScale(unscaledDeltaTime);

        // These observers continue receiving ticks during pause.
        unscaledBuffer.Clear();
        unscaledBuffer.AddRange(unscaledObservers);

        foreach (var observer in unscaledBuffer)
        {
            if (unscaledObservers.Contains(observer))
                observer.UnscaledTick(unscaledDeltaTime);
        }

        if (IsPaused)
            return;

        frameBuffer.Clear();
        frameBuffer.AddRange(frameObservers);

        foreach (var observer in frameBuffer)
        {
            if (IsPaused)
                break;

            if (frameObservers.Contains(observer))
                observer.Tick(Time.deltaTime);
        }
    }

    /// <summary>Ticks physics observers if not paused.</summary>
    private void FixedUpdate()
    {
        if (IsPaused)
            return;

        physicsBuffer.Clear();
        physicsBuffer.AddRange(physicsObservers);

        foreach (var observer in physicsBuffer)
        {
            if (IsPaused)
                break;

            if (physicsObservers.Contains(observer))
                observer.FixedTick(Time.fixedDeltaTime);
        }
    }

    /// <summary>Advances a running time-scale transition.</summary>
    private void UpdateScale(float unscaledDeltaTime)
    {
        if (IsPaused || !isTransitioning)
            return;

        transitionElapsed += unscaledDeltaTime;

        float progress = Mathf.Clamp01(
            transitionElapsed / transitionDuration
        );

        currentScale = Mathf.Lerp(
            startScale,
            targetScale,
            Mathf.SmoothStep(0f, 1f, progress)
        );

        if (progress >= 1f)
            isTransitioning = false;

        ApplyScale();
    }

    /// <summary>Writes the scale (or 0 while paused) to Time.timeScale.</summary>
    private void ApplyScale()
    {
        Time.timeScale = IsPaused ? 0f : currentScale;
    }
}