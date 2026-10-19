using System.Collections.Generic;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    private readonly HashSet<IFrameTick> frameObservers = new();
    private readonly HashSet<IPhysicsTick> physicsObservers = new();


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
        foreach (var observer in frameObservers)
            observer.Tick(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        foreach (var observer in physicsObservers)
            observer.FixedTick(Time.fixedDeltaTime);
    }
}