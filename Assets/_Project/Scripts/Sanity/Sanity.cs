using System;

public sealed class Sanity
{
    public float Current { get; private set; }
    public float Maximum { get; }

    public event Action<float> OnChanged;

    public Sanity(float maximum)
    {
        Maximum = maximum;
        Current = maximum;
    }

    public void Add(float amount)
    {
        Current = Math.Clamp(Current + amount, 0f, Maximum);
        OnChanged?.Invoke(Current);
    }
}