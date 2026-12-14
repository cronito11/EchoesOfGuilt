/*
 * Program:        Echoes of Guilt
 * File:           MenuManager.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    Main menu controller: Play (difficulty select), Instructions, Options and Quit popups.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 *   2026-12-02  Chiayi Lin                  Play opens the difficulty select panel; Start loads the level
 *   2026-12-02  Chiayi Lin                  Play is selected by default; closing a popup refocuses its button
 *   2026-12-02  Chiayi Lin                  Keep keyboard / gamepad focus inside the open popup
 *   2026-12-02  Chiayi Lin                  Start begins a new run (clears health / sanity carried between bosses)
 *   2026-12-03  Chiayi Lin                  Add difficulty effect
 *   2026-12-04  Yu-Hsuan Chen               Reset time scale on load so focus animations play after leaving a paused level
 *   2026-12-05  Ernest Kukurudziak          Inject RunProgress
 *   2026-12-06  Ernest Kukurudziak          Added cutscenes 2 and 3, between level scene
 */
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
// External code: VContainer (hadashiA, MIT) - injects the scene manager.
using VContainer;
/// <summary>Main menu: Play button and one popup at a time over a modal background.</summary>
public sealed class MenuManager : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameplaySceneName;

    // GUI: selected when the menu opens (Play), so keyboard / gamepad work right away.
    [Header("Focus")]
    [SerializeField] private Selectable firstSelected;

    // GUI: each popup is its own panel; only one is open at a time.
    [Header("Popups")]
    [SerializeField] private GameObject instructionsPopup;
    [SerializeField] private GameObject optionsPopup;
    [SerializeField] private GameObject quitConfirmationPopup;
    // GUI: shown after Play; its Start button loads the level.
    [SerializeField] private GameObject difficultySelectPopup;

    // GUI: a semi-transparent full-screen background behind the open popup; it dims the menu and blocks clicks on it.
    [Header("Modal Background")]
    [SerializeField] private GameObject modalBackground;

    private GameObject activePopup;
    // The menu button that opened the current popup; it gets focus back when the popup closes.
    private GameObject popupOpener;
    // Last focused object that was allowed (inside the open popup, or on the menu); focus falls back to it.
    private GameObject lastValidSelection;
    private bool isLoading;

    private IGameSceneManager sceneManager;
    private PlayerCarryOver carryOver;
    private RunProgress runProgress;

    // VContainer calls this after creation.
    /// <summary>Receives the scene manager.</summary>
    [Inject]
    public void Construct(IGameSceneManager sceneManager, PlayerCarryOver carryOver, RunProgress runProgress)
    {
        this.sceneManager = sceneManager;
        this.carryOver = carryOver;
        this.runProgress = runProgress;
    }

    /// <summary>Resets the time scale and hides all popups at start.</summary>
    private void Awake()
    {
        Time.timeScale = 1f;

        SetActive(instructionsPopup, false);
        SetActive(optionsPopup, false);
        SetActive(quitConfirmationPopup, false);
        SetActive(difficultySelectPopup, false);
        SetActive(modalBackground, false);
    }

    /// <summary>Selects the Play button when the menu opens.</summary>
    private void Start()
    {
        SelectFirst();
    }

    /// <summary>Keeps focus inside the open popup and never empty, for keyboard and gamepad.</summary>
    private void Update()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return;

        GameObject focused = eventSystem.currentSelectedGameObject;

        if (IsValidFocus(focused))
        {
            lastValidSelection = focused;
            return;
        }

        GameObject fallback = IsValidFocus(lastValidSelection) ? lastValidSelection : DefaultFocus();
        if (fallback != null)
        {
            eventSystem.SetSelectedGameObject(fallback);
            lastValidSelection = fallback;
        }
    }

    /// <summary>Play button: opens the difficulty select panel (the level loads from its Start button).</summary>
    public void Play()
    {
        OpenPopup(difficultySelectPopup);
    }

    /// <summary>Start button in the difficulty select panel: loads the gameplay scene.</summary>
    public void StartGame()
    {
        // A new run starts with full health and sanity.
        carryOver?.Clear();
        runProgress?.Clear();
        LoadScene(gameplaySceneName);
    }

    /// <summary>Loads a scene and closes any open popup.</summary>
    public void LoadScene(string sceneName)
    {
        if (sceneManager.LoadScene(sceneName))
            ClosePopup();
    }

    /// <summary>Instructions button: opens the instructions popup.</summary>
    public void OpenInstructions()
    {
        OpenPopup(instructionsPopup);
    }

    /// <summary>Options button: opens the options popup.</summary>
    public void OpenOptions()
    {
        OpenPopup(optionsPopup);
    }

    /// <summary>Quit button: asks for confirmation first.</summary>
    public void RequestQuit()
    {
        OpenPopup(quitConfirmationPopup);
    }

    /// <summary>Closes the open popup and hides the modal background (Back / Close buttons).</summary>
    public void ClosePopup()
    {
        bool wasOpen = activePopup != null;

        HidePopup();

        if (wasOpen)
            RestoreFocus();
    }

    /// <summary>Confirm button in the quit popup: exits the game (stops Play Mode in the Editor).</summary>
    public void ConfirmQuit()
    {
        // Only allow quitting through the confirmation popup.
        if (activePopup == null ||
            activePopup != quitConfirmationPopup)
        {
            return;
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Opens a popup with the modal background, closing any other popup first.</summary>
    private void OpenPopup(GameObject popup)
    {
        // Remember the menu button only when coming from the menu (not when one popup replaces another).
        if (activePopup == null && EventSystem.current != null)
            popupOpener = EventSystem.current.currentSelectedGameObject;

        HidePopup();

        activePopup = popup;
        SetActive(modalBackground, true);
        SetActive(activePopup, true);
    }

    /// <summary>Hides the open popup and the modal background.</summary>
    private void HidePopup()
    {
        SetActive(activePopup, false);
        activePopup = null;

        SetActive(modalBackground, false);
    }

    /// <summary>Gives focus back to the button that opened the popup, or to Play.</summary>
    private void RestoreFocus()
    {
        GameObject opener = popupOpener;
        popupOpener = null;

        if (EventSystem.current != null && opener != null && opener.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(opener);
        else
            SelectFirst();
    }

    /// <summary>True if the object can keep focus: active, and inside the open popup when one is open.</summary>
    private bool IsValidFocus(GameObject target)
    {
        if (target == null || !target.activeInHierarchy)
            return false;

        return activePopup == null || target.transform.IsChildOf(activePopup.transform);
    }

    /// <summary>Where focus goes when nothing valid is selected: the popup's first usable button, or Play.</summary>
    private GameObject DefaultFocus()
    {
        if (activePopup == null)
            return firstSelected != null && firstSelected.gameObject.activeInHierarchy ? firstSelected.gameObject : null;

        foreach (Selectable selectable in activePopup.GetComponentsInChildren<Selectable>())
        {
            if (selectable.IsInteractable() && selectable.navigation.mode != Navigation.Mode.None)
                return selectable.gameObject;
        }

        return null;
    }

    /// <summary>Selects the default menu button (Play).</summary>
    private void SelectFirst()
    {
        if (EventSystem.current != null && firstSelected != null)
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }

    /// <summary>Activates or deactivates an object if it exists.</summary>
    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}