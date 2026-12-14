/*
 * Program:        Echoes of Guilt
 * File:           UiClickSoundOverride.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-05
 * Description:    Gives one UI button its own click sound instead of the default UiClickSound clip.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-04  Siying Li  Add per-button click sound
 *   2026-12-05  Siying Li  Add UI SFX and changed player charged attack sfx
 */
using UnityEngine;

/// <summary>Gives one button its own click sound instead of the default.</summary>
public sealed class UiClickSoundOverride : MonoBehaviour
{
    [SerializeField] private AudioClip clip;

    public AudioClip Clip => clip;
}
