/*
 * Program:        Echoes of Guilt
 * File:           VolumeSelector.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-04
 * Description:    Music / SFX sliders that show and update the saved volume, with keyboard / gamepad navigation.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-12-04  Chiayi Lin  Add volume sliders
 */
using UnityEngine;
using UnityEngine.UI;
// External code: VContainer (hadashiA, MIT) - injects the volume settings.
using VContainer;

/// <summary>
/// Syncs the Music / SFX sliders with VolumeSettings: the saved volume is shown whenever the panel opens,
/// and moving a slider applies and saves it right away.
/// </summary>
public sealed class VolumeSelector : MonoBehaviour
{
    // GUI: horizontal sliders, Min 0 / Max 1. Left / Right change the value; Up / Down move between them.
    [Header("Sliders")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    // Navigation: Up from the Music slider goes here (Options: the Volume tab).
    [Header("Navigation")]
    [SerializeField] private Selectable upFromFirst;

    private VolumeSettings settings;

    // VContainer calls this after creation.
    /// <summary>Receives the shared volume settings.</summary>
    [Inject]
    public void Construct(VolumeSettings settings)
    {
        this.settings = settings;

        if (isActiveAndEnabled)
            Refresh();
    }

    /// <summary>Sets up navigation and listens to both sliders.</summary>
    private void Awake()
    {
        SetupNavigation();

        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(value => settings?.SetMusic(value));

        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(value => settings?.SetSfx(value));
    }

    /// <summary>Shows the saved volume every time the panel opens.</summary>
    private void OnEnable()
    {
        Refresh();
    }

    /// <summary>Moves the sliders to the saved volume without re-saving it.</summary>
    private void Refresh()
    {
        if (settings == null)
            return;

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(settings.Music);

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(settings.Sfx);
    }

    /// <summary>
    /// Explicit navigation instead of Automatic, so Up / Down don't jump to the close button or the main menu
    /// behind the popup. Left / Right are left empty: a horizontal slider uses them to change its value.
    /// </summary>
    private void SetupNavigation()
    {
        if (musicSlider != null)
        {
            musicSlider.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = upFromFirst,
                selectOnDown = sfxSlider
            };
        }

        if (sfxSlider != null)
        {
            sfxSlider.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = musicSlider != null ? musicSlider : upFromFirst,
                selectOnDown = null
            };
        }
    }
}
