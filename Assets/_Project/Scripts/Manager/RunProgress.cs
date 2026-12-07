using UnityEngine;

public sealed class RunProgress
{
    public string LastBeatenLevel { get; private set; }
    public void MarkBeaten(string level) => LastBeatenLevel = level;
    public void Clear() => LastBeatenLevel = null;
}
