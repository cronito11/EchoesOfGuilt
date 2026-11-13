using System.Collections.Generic;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    private readonly HashSet<IFrameTick> frameObservers = new();
    private readonly HashSet<IPhysicsTick> physicsObservers = new();
    private readonly HashSet<IUnscaledFrameTick> unscaledObservers = new();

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

    public void RegisterFrame(IFrameTick observer)
        => frameObservers.Add(observer);

    public void UnregisterFrame(IFrameTick observer)
        => frameObservers.Remove(observer);

    public void RegisterPhysics(IPhysicsTick observer)
        => physicsObservers.Add(observer);

    public void UnregisterPhysics(IPhysicsTick observer)
        => physicsObservers.Remove(observer);

    public void RegisterUnscaled(IUnscaledFrameTick observer)
        => unscaledObservers.Add(observer);

    public void UnregisterUnscaled(IUnscaledFrameTick observer)
        => unscaledObservers.Remove(observer);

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

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        ApplyScale();
    }

    private void Awake()
    {
        ApplyScale();
    }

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

    private void ApplyScale()
    {
        Time.timeScale = IsPaused ? 0f : currentScale;
    }
}