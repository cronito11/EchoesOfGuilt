/*
 * Program:        Echoes of Guilt
 * File:           DifficultySelector.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-04
 * Description:    Easy / Medium / Hard toggle group that shows and updates the saved difficulty, with a ">" selector
 *                 on the focused toggle.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty selection
 *   2026-12-02  Chiayi Lin  Show the selector on the focused toggle
 *   2026-12-02  Chiayi Lin  Explicit navigation so focus doesn't leave the toggles by accident
 *   2026-12-04  Yu-Hsuan Chen  Read-only mode for the pause menu settings
 */
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
// External code: VContainer (hadashiA, MIT) - injects the difficulty settings.
using VContainer;

/// <summary>
/// Syncs a toggle group with DifficultySettings: the saved difficulty is checked whenever the group is shown,
/// and picking a toggle saves the new difficulty right away.
/// </summary>
public sealed class DifficultySelector : MonoBehaviour
{
    // GUI: one toggle per difficulty, in enum order (Easy, Medium, Hard).
    [Header("Toggles (Easy, Medium, Hard)")]
    [SerializeField] private Toggle[] toggles;

    // On: the checked toggle gets keyboard / gamepad focus when the group is shown (difficulty panel after Play).
    // Off: focus stays where it is (Options tab buttons).
    [SerializeField] private bool focusOnEnable;

    // On: shows the saved difficulty but it can't be changed (Pause menu settings: chosen at the start of a run).
    // The toggles become non-interactable, so they use their Disabled Color tint.
    [SerializeField] private bool readOnly;

    // GUI: how faded the toggles (radio, name, description) look when read-only; 1 = not faded.
    [SerializeField, Range(0f, 1f)] private float readOnlyAlpha = 0.4f;

    // GUI: what gets faded when read-only (Options: the Difficulty content, so the title fades too).
    // Empty = only this toggle group.
    [SerializeField] private GameObject readOnlyFadeRoot;

    // GUI: each toggle's child with this name (the ">" cursor) is shown only while that toggle has focus.
    [SerializeField] private string selectorName = "Selector";

    // Navigation: Up/Down move between the toggles; Left/Right stay. Leave empty to stay on the first / last toggle.
    [Header("Navigation")]
    [SerializeField] private Selectable upFromFirst;   // Options: the Difficulty tab
    [SerializeField] private Selectable downFromLast;  // Difficulty panel: the Start button

    private DifficultySettings settings;
    private GameObject lastFocused;
    private GameObject[] selectors;

    // VContainer calls this after creation.
    /// <summary>Receives the shared difficulty settings.</summary>
    [Inject]
    public void Construct(DifficultySettings settings)
    {
        this.settings = settings;

        if (isActiveAndEnabled)
            Refresh();
    }

    /// <summary>Sets up navigation, finds each toggle's selector and listens to each toggle.</summary>
    private void Awake()
    {
        if (readOnly)
        {
            MakeReadOnly();
            return;
        }

        SetupNavigation();

        selectors = new GameObject[toggles.Length];

        for (int i = 0; i < toggles.Length; i++)
        {
            if (toggles[i] == null)
                continue;

            Transform selector = toggles[i].transform.Find(selectorName);
            if (selector != null)
                selectors[i] = selector.gameObject;

            Difficulty difficulty = (Difficulty)i;
            toggles[i].onValueChanged.AddListener(isOn =>
            {
                if (isOn && settings != null)
                    settings.Set(difficulty);
            });
        }
    }

    /// <summary>Checks the saved difficulty every time the group is shown.</summary>
    private void OnEnable()
    {
        Refresh();

        if (readOnly)
            return;

        if (focusOnEnable && EventSystem.current != null)
        {
            Toggle current = CurrentToggle();
            if (current != null)
                EventSystem.current.SetSelectedGameObject(current.gameObject);
        }

        lastFocused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        // Runs before the group is drawn, so an old selector never flashes.
        ShowSelector(lastFocused);
    }

    /// <summary>When focus moves into the group from outside, lands on the checked toggle instead of the nearest one.</summary>
    private void Update()
    {
        if (readOnly || EventSystem.current == null)
            return;

        GameObject focused = EventSystem.current.currentSelectedGameObject;
        if (focused == lastFocused)
            return;

        // Only for keyboard / gamepad navigation; a mouse / touch press already picks the toggle it hits.
        if (IsOwnToggle(focused) && !IsOwnToggle(lastFocused) && !IsPointerPressed())
        {
            Toggle current = CurrentToggle();
            if (current != null && current.gameObject != focused)
            {
                EventSystem.current.SetSelectedGameObject(current.gameObject);
                focused = current.gameObject;
            }
        }

        lastFocused = focused;
        ShowSelector(focused);
    }

    /// <summary>Shows the selector only on the toggle that has focus (none if focus is outside the group).</summary>
    private void ShowSelector(GameObject focused)
    {
        if (selectors == null)
            return;

        for (int i = 0; i < selectors.Length; i++)
        {
            if (selectors[i] != null)
                selectors[i].SetActive(focused != null && toggles[i] != null && toggles[i].gameObject == focused);
        }
    }

    /// <summary>
    /// Explicit navigation instead of Automatic, so pressing past the ends or Left/Right doesn't jump to the
    /// panel's close button or the main menu behind the popup.
    /// </summary>
    private void SetupNavigation()
    {
        for (int i = 0; i < toggles.Length; i++)
        {
            if (toggles[i] == null)
                continue;

            Navigation navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? toggles[i - 1] : upFromFirst,
                selectOnDown = i < toggles.Length - 1 ? toggles[i + 1] : downFromLast,
                selectOnLeft = null,
                selectOnRight = null
            };

            toggles[i].navigation = navigation;
        }
    }

    /// <summary>
    /// View only: toggles can't be clicked or focused, and no listener saves a change. Their selectors are
    /// never shown because they can't get focus.
    /// </summary>
    private void MakeReadOnly()
    {
        // GUI: fades the toggles (and the title, via Read Only Fade Root) so it reads as "can't pick".
        GameObject fadeRoot = readOnlyFadeRoot != null ? readOnlyFadeRoot : gameObject;
        if (!fadeRoot.TryGetComponent(out CanvasGroup group))
            group = fadeRoot.AddComponent<CanvasGroup>();

        group.alpha = readOnlyAlpha;
        group.interactable = false;

        foreach (Toggle toggle in toggles)
        {
            if (toggle == null)
                continue;

            toggle.interactable = false;
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };

            Transform selector = toggle.transform.Find(selectorName);
            if (selector != null)
                selector.gameObject.SetActive(false);
        }
    }

    /// <summary>Checks the toggle matching the saved difficulty without re-saving it.</summary>
    private void Refresh()
    {
        if (settings == null)
            return;

        for (int i = 0; i < toggles.Length; i++)
        {
            if (toggles[i] != null)
                toggles[i].SetIsOnWithoutNotify(i == (int)settings.Current);
        }
    }

    /// <summary>The toggle for the saved difficulty (null if not set up).</summary>
    private Toggle CurrentToggle()
    {
        if (settings == null)
            return null;

        int index = (int)settings.Current;
        return index >= 0 && index < toggles.Length ? toggles[index] : null;
    }

    /// <summary>True while the mouse button or a touch is held down.</summary>
    private static bool IsPointerPressed()
    {
        return (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
               (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
    }

    /// <summary>True if the object is one of this group's toggles.</summary>
    private bool IsOwnToggle(GameObject target)
    {
        if (target == null)
            return false;

        foreach (Toggle toggle in toggles)
        {
            if (toggle != null && toggle.gameObject == target)
                return true;
        }

        return false;
    }
}
