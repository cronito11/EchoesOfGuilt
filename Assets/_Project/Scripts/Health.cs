using System;

public sealed class Health
{
    public float Current { get; private set; }
    public float Maximum { get; }
    public bool IsDead => Current <= 0f;

    public event Action OnDeath;
    public event Action<float> OnChanged;

    public Health(float maximum)
        : this(maximum, maximum)
    {
    }

    public Health(float maximum, float current)
    {
        if (maximum <= 0f)
            throw new ArgumentOutOfRangeException(nameof(maximum));

        Maximum = maximum;
        Current = Math.Clamp(current, 0f, maximum);
    }

    public void Add(float amount)
    {
        if (IsDead)
            return;

        Current = Math.Clamp(Current + amount, 0f, Maximum);
        UnityEngine.Debug.Log($"Health changed by {amount}. Current health: {Current}/{Maximum}");
        OnChanged?.Invoke(Current);

        if (IsDead)
            OnDeath?.Invoke();
    }

    public void Revive(float amount)
    {
        if (!IsDead)
            return;

        Current = Math.Clamp(amount, 0f, Maximum);
        OnChanged?.Invoke(Current);
    }

    public void Revive()
     => Revive(Maximum);

}