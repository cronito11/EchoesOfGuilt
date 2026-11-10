using UnityEngine;

public sealed class TimedVfx : MonoBehaviour
{
    private const float LoopingFallbackDuration = 1f;
    private const float MaxLingerTime = 5f;

    private ParticleSystem[] systems;
    private float stopAt;
    private float destroyAt;
    private bool stopped;

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float duration,
        Transform parent = null, float maxLinger = MaxLingerTime)
    {
        if (prefab == null)
            return null;

        var instance = Instantiate(prefab, position, rotation, parent);
        instance.AddComponent<TimedVfx>().Begin(duration, maxLinger);
        return instance;
    }

    private void Begin(float duration, float maxLinger)
    {
        systems = GetComponentsInChildren<ParticleSystem>();
        if (duration <= 0f)
            duration = EstimateEmitTime(systems);
        stopAt = Time.time + duration;
        destroyAt = stopAt + Mathf.Max(0f, maxLinger);
    }

    private void Update()
    {
        if (!stopped && Time.time >= stopAt)
        {
            stopped = true;
            foreach (var system in systems)
                if (system != null)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        if (stopped && (!AnyAlive() || Time.time >= destroyAt))
            Destroy(gameObject);
    }

    private bool AnyAlive()
    {
        foreach (var system in systems)
            if (system != null && system.IsAlive(false))
                return true;
        return false;
    }

    private static float EstimateEmitTime(ParticleSystem[] systems)
    {
        var longest = 0.1f;
        foreach (var system in systems)
        {
            var main = system.main;
            var emitTime = main.loop ? LoopingFallbackDuration : main.duration;
            longest = Mathf.Max(longest, main.startDelay.constantMax + emitTime);
        }
        return longest;
    }
}
