/*
 * Program:        Echoes of Guilt
 * File:           VolumeSettings.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-04
 * Description:    Stores the music / SFX volume for the whole game, saves it between sessions and applies it to
 *                 the MainMixer.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-12-04  Chiayi Lin  Add volume settings
 */
using UnityEngine;
using UnityEngine.Audio;
// External code: VContainer (hadashiA, MIT) - IStartable applies the saved volume when the game starts.
using VContainer.Unity;

/// <summary>
/// Music / SFX volume (0 to 1), shared by every scene (registered as an entry point in RootLifetimeScope).
/// Saved in PlayerPrefs and written to the mixer's exposed parameters, so every AudioSource routed to the
/// Music / SFX groups follows it.
/// </summary>
public sealed class VolumeSettings : IStartable
{
    private const string MusicPrefsKey = "MusicVolume";
    private const string SfxPrefsKey = "SfxVolume";

    // Exposed parameter names in MainMixer.
    private const string MusicParameter = "MusicVolume";
    private const string SfxParameter = "SFXVolume";

    private const float DefaultVolume = 0.8f;
    private const float MinDecibels = -80f;

    private readonly AudioMixer mixer;

    public float Music { get; private set; }
    public float Sfx { get; private set; }

    /// <summary>Loads the saved volumes (default if none).</summary>
    public VolumeSettings(AudioMixer mixer)
    {
        this.mixer = mixer;
        Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPrefsKey, DefaultVolume));
        Sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPrefsKey, DefaultVolume));
    }

    // VContainer calls this once at startup. AudioMixer.SetFloat is often ignored during Awake, so it waits for Start.
    /// <summary>Applies the saved volumes to the mixer.</summary>
    public void Start()
    {
        Apply(MusicParameter, Music);
        Apply(SfxParameter, Sfx);
    }

    /// <summary>Changes, applies and saves the music volume.</summary>
    public void SetMusic(float value)
    {
        Music = Mathf.Clamp01(value);
        Apply(MusicParameter, Music);
        Save(MusicPrefsKey, Music);
    }

    /// <summary>Changes, applies and saves the SFX volume.</summary>
    public void SetSfx(float value)
    {
        Sfx = Mathf.Clamp01(value);
        Apply(SfxParameter, Sfx);
        Save(SfxPrefsKey, Sfx);
    }

    /// <summary>Writes a 0-1 volume to a mixer parameter in decibels.</summary>
    private void Apply(string parameter, float value)
    {
        if (mixer != null)
            mixer.SetFloat(parameter, ToDecibels(value));
    }

    private static void Save(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    /// <summary>Linear 0-1 to decibels, so the slider sounds even across its range (0 = silent).</summary>
    private static float ToDecibels(float value)
    {
        return value <= 0.0001f ? MinDecibels : Mathf.Log10(value) * 20f;
    }
}
