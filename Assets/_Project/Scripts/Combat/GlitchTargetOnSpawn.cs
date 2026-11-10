using UnityEngine;

public sealed class GlitchTargetOnSpawn : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float duration = 0.4f;
    [SerializeField, Range(0f, 1f)] private float strength = 1f;

    private void Start()
    {
        var target = GetComponentInParent<HitGlitchEffect>();
        if (target != null)
            target.Play(duration, strength);
    }
}
