using System;

public interface IPanicChallenge
{
    event Action<bool> OnCompleted;

    bool IsRunning { get; }
    float RemainingTime { get; }

    void Configure(float duration);
    void Begin();
    void Cancel();
}