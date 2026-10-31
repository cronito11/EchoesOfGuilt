using System.Collections.Generic;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    private readonly HashSet<IFrameTick> frameObservers = new();
    private readonly HashSet<IPhysicsTick> physicsObservers = new();

    // Snapshots so observers can register/unregister during a tick
    private readonly List<IFrameTick> frameBuffer = new();
    private readonly List<IPhysicsTick> physicsBuffer = new();


    public void RegisterFrame(IFrameTick observer)
        => frameObservers.Add(observer);

    public void UnregisterFrame(IFrameTick observer)
        => frameObservers.Remove(observer);

    public void RegisterPhysics(IPhysicsTick observer)
        => physicsObservers.Add(observer);

    public void UnregisterPhysics(IPhysicsTick observer)
        => physicsObservers.Remove(observer);

    private void Update()
    {
        frameBuffer.Clear();
        frameBuffer.AddRange(frameObservers);
        foreach (var observer in frameBuffer)
            if (frameObservers.Contains(observer))
                observer.Tick(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        physicsBuffer.Clear();
        physicsBuffer.AddRange(physicsObservers);
        foreach (var observer in physicsBuffer)
            if (physicsObservers.Contains(observer))
                observer.FixedTick(Time.fixedDeltaTime);
    }
}