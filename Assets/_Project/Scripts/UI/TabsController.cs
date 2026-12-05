/*
 * Program:        Echoes of Guilt
 * File:           InstructionTabs.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-04
 * Description:    Popup tabs (Instructions: Control / Sanity / Rule, Options: Difficulty / Volume): highlights the
 *                 selected tab and shows its content.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-30  Chiayi Lin  Add instruction tabs
 *   2026-11-30  Chiayi Lin  Esc / gamepad B closes the popup
 *   2026-12-02  Chiayi Lin  Also used by the Options popup
 *   2026-12-04  Chiayi Lin  Each tab's Down goes to its own content
 *   2026-12-04  Yu-Hsuan Chen  Show the ">" selector on the focused tab, like the difficulty toggles
 *   2026-12-04  Yu-Hsuan Chen  No Down into content that can't be used (read-only difficulty)
 */
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Switches the popup between its tabs; only the selected tab's content is visible, and the focused tab
/// shows its ">" selector.
/// </summary>
public sealed class TabsController : MonoBehaviour
{
    /// <summary>One tab button and the content panel it shows.</summary>
    [System.Serializable]
    private sealed class Tab
    {
        public Button button;
        public GameObject content;

        // Optional: where Down goes from this tab button (e.g. Difficulty: Medium toggle, Volume: Music slider).
        // Empty = keep the button's own navigation.
        public Selectable firstContent;

        // Optional: the ">" cursor child, shown only while this tab button has focus.
        public GameObject selector;

        // Read from the button in Awake: its Source Image = normal, Sprite Swap Selected Sprite = selected,
        // child Text (TMP) = label.
        [System.NonSerialized] public Sprite normalSprite;
        [System.NonSerialized] public Sprite selectedSprite;
        [System.NonSerialized] public TMP_Text label;
    }

    // GUI: tab buttons in a row (Control, Sanity, Rule); the content text under them changes with the selected tab.
    [Header("Tabs (Control, Sanity, Rule)")]
    [SerializeField] private Tab[] tabs;
    [SerializeField] private int defaultTab = 0;

    // GUI: the "x" button in the popup corner; Esc / gamepad B (UI Cancel) presses it.
    [Header("Close")]
    [SerializeField] private Button closeButton;

    [Header("Text Colors")]
    [SerializeField] private Color selectedTextColor = Color.black;
    [SerializeField] private Color normalTextColor = Color.white;

    private int currentIndex = -1;
    private GameObject lastFocused;

    /// <summary>Stores each tab's normal / selected sprites and label.</summary>
    private void Awake()
    {
        foreach (Tab tab in tabs)
        {
            if (tab.button == null)
                continue;

            if (tab.button.image != null)
                tab.normalSprite = tab.button.image.sprite;

            tab.selectedSprite = tab.button.spriteState.selectedSprite;

            // The ">" selector is also a TMP text, so it's skipped.
            tab.label = SelectableLabelColor.FindLabel(tab.button.transform, tab.selector);

            if (tab.selector == null && tab.button.GetComponentsInChildren<TMP_Text>(true).Length > 1)
            {
                Debug.LogWarning($"{name}: '{tab.button.name}' has more than one text but no Selector assigned; " +
                                 "assign its Selector, or the \">\" may be taken as the label.", this);
            }
        }
    }

    /// <summary>
    /// Points each tab's Down at its own content. Runs in Start, after every Awake, so it wins over a
    /// NavigationGroup on the tab row (which gives all tabs the same Down).
    /// </summary>
    private void Start()
    {
        foreach (Tab tab in tabs)
            ApplyDownNavigation(tab, true);
    }

    /// <summary>
    /// Sets the tab button's Down to its First Content, or to nothing if that content can't be used
    /// (e.g. the read-only difficulty toggles in the pause menu): Unity would still move focus onto a
    /// non-interactable target.
    /// </summary>
    private void ApplyDownNavigation(Tab tab, bool warn)
    {
        if (tab.button == null || tab.firstContent == null)
            return;

        Navigation navigation = tab.button.navigation;
        if (navigation.mode != Navigation.Mode.Explicit)
        {
            if (warn)
                Debug.LogWarning($"{name}: '{tab.button.name}' navigation is not Explicit, so First Content is ignored.", this);
            return;
        }

        navigation.selectOnDown = tab.firstContent.IsInteractable() ? tab.firstContent : null;
        tab.button.navigation = navigation;
    }

    /// <summary>Goes back to the default tab every time the popup opens and gives it keyboard / gamepad focus.</summary>
    private void OnEnable()
    {
        Select(defaultTab);

        if (EventSystem.current != null && defaultTab >= 0 && defaultTab < tabs.Length &&
            tabs[defaultTab].button != null)
        {
            EventSystem.current.SetSelectedGameObject(tabs[defaultTab].button.gameObject);
        }

        lastFocused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        // Runs before the popup is drawn, so an old selector never flashes.
        ShowSelector(lastFocused);
    }

    /// <summary>Cancel presses the close button; otherwise switches tab when focus moves onto a tab button.</summary>
    private void Update()
    {
        if (EventSystem.current == null)
            return;

        if (closeButton != null && IsCancelPressed())
        {
            closeButton.onClick.Invoke();
            return;
        }

        GameObject focused = EventSystem.current.currentSelectedGameObject;
        if (focused != lastFocused)
        {
            lastFocused = focused;
            ShowSelector(focused);
        }

        if (focused == null)
            return;

        for (int i = 0; i < tabs.Length; i++)
        {
            if (i != currentIndex && tabs[i].button != null && tabs[i].button.gameObject == focused)
            {
                Select(i);
                return;
            }
        }
    }

    /// <summary>Highlights the tab at index and shows only its content.</summary>
    public void Select(int index)
    {
        if (tabs == null || index < 0 || index >= tabs.Length)
            return;

        currentIndex = index;

        for (int i = 0; i < tabs.Length; i++)
        {
            bool isSelected = i == index;
            Tab tab = tabs[i];

            if (tab.button != null && tab.button.image != null)
                tab.button.image.sprite = isSelected && tab.selectedSprite != null ? tab.selectedSprite : tab.normalSprite;

            if (tab.label != null)
                tab.label.color = isSelected ? selectedTextColor : normalTextColor;

            if (tab.content != null)
                tab.content.SetActive(isSelected);
        }

        // The content just ran its Awake (it may have made itself read-only), so refresh where Down goes.
        ApplyDownNavigation(tabs[index], false);
    }

    /// <summary>Shows the selector only on the tab button that has focus (none if focus is outside the tabs).</summary>
    private void ShowSelector(GameObject focused)
    {
        foreach (Tab tab in tabs)
        {
            if (tab.selector != null)
                tab.selector.SetActive(focused != null && tab.button != null && tab.button.gameObject == focused);
        }
    }

    /// <summary>True on the frame the UI Cancel action (Esc / gamepad East) is pressed.</summary>
    private static bool IsCancelPressed()
    {
        InputSystemUIInputModule module = EventSystem.current.currentInputModule as InputSystemUIInputModule;
        if (module == null || module.cancel == null || module.cancel.action == null)
            return false;

        return module.cancel.action.WasPressedThisFrame();
    }
}
