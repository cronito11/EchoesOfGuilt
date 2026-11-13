/*
 * Program:        Echoes of Guilt
 * File:           GlitchTargetOnSpawn.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-10
 * Description:    Plays the glitch shader effect on the parent target when a hit VFX spawns.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 */
using UnityEngine;

/// <summary>Plays the parent target's HitGlitchEffect when this hit effect spawns.</summary>
public sealed class GlitchTargetOnSpawn : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float duration = 0.4f;
    [SerializeField, Range(0f, 1f)] private float strength = 1f;

    /// <summary>Finds the HitGlitchEffect on a parent and plays it.</summary>
    private void Start()
    {
        var target = GetComponentInParent<HitGlitchEffect>();
        if (target != null)
            target.Play(duration, strength);
    }
}
