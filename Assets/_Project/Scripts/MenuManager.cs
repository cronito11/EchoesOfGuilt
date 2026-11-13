/*
 * Program:        Echoes of Guilt
 * File:           MenuManager.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-11
 * Description:    Main menu controller: Play, Instructions, Options and Quit popups.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 */
using UnityEngine;
using UnityEngine.SceneManagement;
// External code: VContainer (hadashiA, MIT) - injects the scene manager.
using VContainer;
/// <summary>Main menu: Play button and one popup at a time over a modal background.</summary>
public sealed class MenuManager : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameplaySceneName;

    // GUI: each popup is its own panel; only one is open at a time.
    [Header("Popups")]
    [SerializeField] private GameObject instructionsPopup;
    [SerializeField] private GameObject optionsPopup;
    [SerializeField] private GameObject quitConfirmationPopup;

    // GUI: a semi-transparent full-screen background behind the open popup; it dims the menu and blocks clicks on it.
    [Header("Modal Background")]
    [SerializeField] private GameObject modalBackground;

    private GameObject activePopup;
    private bool isLoading;

    private IGameSceneManager sceneManager;

    // VContainer calls this after creation.
    /// <summary>Receives the scene manager.</summary>
    [Inject]
    public void Construct(IGameSceneManager sceneManager)
    {
        this.sceneManager = sceneManager;
    }

    /// <summary>Hides all popups at start.</summary>
    private void Awake()
    {
        SetActive(instructionsPopup, false);
        SetActive(optionsPopup, false);
        SetActive(quitConfirmationPopup, false);
        SetActive(modalBackground, false);
    }

    /// <summary>Play button: loads the gameplay scene.</summary>
    public void Play()
    {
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
        SetActive(activePopup, false);
        activePopup = null;

        SetActive(modalBackground, false);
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
        ClosePopup();

        activePopup = popup;
        SetActive(modalBackground, true);
        SetActive(activePopup, true);
    }

    /// <summary>Activates or deactivates an object if it exists.</summary>
    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}