/*
 * Program:        Echoes of Guilt
 * File:           UiClickSound.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-05
 * Description:    Plays a click sound whenever an interactable UI element is clicked or submitted, in every scene.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-04  Siying Li  Add UI click sound
 *   2026-12-04  Siying Li  Per-button sound with UiClickSoundOverride
 *   2026-12-04  Siying Li  Skip mini-game buttons; PanicController plays their sound
 *   2026-12-05  Siying Li  Add UI SFX and changed player charged attack sfx
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Plays a click sound when the player clicks or submits an interactable UI element.</summary>
public sealed class UiClickSound : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickSfx;

    private readonly List<RaycastResult> hits = new();

    /// <summary>Plays the click for a mouse click or a Submit press on the selected element.</summary>
    private void Update()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null || sfxSource == null) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            Play(UnderPointer(eventSystem, Mouse.current.position.ReadValue()));
        else if (SubmitPressed(eventSystem))
            Play(eventSystem.currentSelectedGameObject);
    }

    /// <summary>Plays the element's own or the default click; skips disabled and mini-game buttons.</summary>
    private void Play(GameObject target)
    {
        if (target == null) return;
        var selectable = target.GetComponentInParent<Selectable>();
        if (selectable == null || !selectable.IsInteractable()) return;
        if (selectable.GetComponentInParent<PanicChallenge>() != null) return;

        var custom = selectable.GetComponent<UiClickSoundOverride>();
        var clip = custom != null ? custom.Clip : clickSfx;
        if (clip != null)
            sfxSource.PlayOneShot(clip);
    }

    /// <summary>The topmost UI object under a screen position.</summary>
    private GameObject UnderPointer(EventSystem eventSystem, Vector2 position)
    {
        hits.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, hits);
        return hits.Count > 0 ? hits[0].gameObject : null;
    }

    /// <summary>True on the frame the UI Submit action was pressed.</summary>
    private static bool SubmitPressed(EventSystem eventSystem)
        => eventSystem.currentInputModule is InputSystemUIInputModule module &&
           module.submit != null && module.submit.action != null &&
           module.submit.action.WasPressedThisFrame();
}
