using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
public sealed class MenuManager : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameplaySceneName;

    [Header("Popups")]
    [SerializeField] private GameObject instructionsPopup;
    [SerializeField] private GameObject optionsPopup;
    [SerializeField] private GameObject quitConfirmationPopup;

    [Header("Modal Background")]
    [SerializeField] private GameObject modalBackground;

    private GameObject activePopup;
    private bool isLoading;

    private IGameSceneManager sceneManager;

    [Inject]
    public void Construct(IGameSceneManager sceneManager)
    {
        this.sceneManager = sceneManager;
    }

    private void Awake()
    {
        SetActive(instructionsPopup, false);
        SetActive(optionsPopup, false);
        SetActive(quitConfirmationPopup, false);
        SetActive(modalBackground, false);
    }

    public void Play()
    {
        LoadScene(gameplaySceneName);
    }

    public void LoadScene(string sceneName)
    {
        if (sceneManager.LoadScene(sceneName))
            ClosePopup();
    }

    public void OpenInstructions()
    {
        OpenPopup(instructionsPopup);
    }

    public void OpenOptions()
    {
        OpenPopup(optionsPopup);
    }

    public void RequestQuit()
    {
        OpenPopup(quitConfirmationPopup);
    }

    public void ClosePopup()
    {
        SetActive(activePopup, false);
        activePopup = null;

        SetActive(modalBackground, false);
    }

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

    private void OpenPopup(GameObject popup)
    {
        ClosePopup();

        activePopup = popup;
        SetActive(modalBackground, true);
        SetActive(activePopup, true);
    }

    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}