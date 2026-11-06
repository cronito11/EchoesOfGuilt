public sealed class Sanity
{
    public float Current { get; private set; }
    public float Maximum { get; }

    public Sanity(float maximum)
    {
        Maximum = maximum;
        Current = maximum;
    }

    public void Add(float amount)
    {
        Current = System.Math.Clamp(Current + amount, 0f, Maximum);
        // UnityEngine.Debug.Log($"Sanity changed by {amount}. Current sanity: {Current}/{Maximum}");
    }
}