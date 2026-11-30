using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable symbol button. Timing and pause are owned by the challenge.</summary>
[RequireComponent(typeof(Button))]
public sealed class SequenceButton : MonoBehaviour
{
    [SerializeField] private Image symbolImage;
    [SerializeField] private Image outlineImage;
    [SerializeField] private GameObject highlight;
    [SerializeField] private Color normalColor = new Color32(232, 225, 211, 255);
    [SerializeField] private Color activeColor = new Color32(242, 212, 155, 255);
    [SerializeField] private Color mistakeColor = new Color32(182, 83, 83, 255);

    private Button button;
    private int symbolIndex;
    private Action<int> onSelected;

    public bool IsConfigured => symbolImage != null;

    private void Awake() => Initialize();

    private void Initialize()
    {
        if (button != null) return;
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    public void Configure(Sprite sprite, int index, Action<int> callback)
    {
        Initialize();
        if (symbolImage != null)
        {
            symbolImage.sprite = sprite;
            symbolImage.preserveAspect = true;
        }
        symbolIndex = index;
        onSelected = callback;
        SetHighlighted(false);
        SetInteractable(false);
    }

    public void SetInteractable(bool interactable)
    {
        Initialize();
        button.interactable = interactable;
    }

    public void SetHighlighted(bool active, bool mistake = false)
    {
        Color color = active ? (mistake ? mistakeColor : activeColor) : normalColor;
        if (symbolImage != null) symbolImage.color = color;
        if (outlineImage != null) outlineImage.color = color;
        if (highlight != null) highlight.SetActive(active);
    }

    public void Clear()
    {
        onSelected = null;
        SetInteractable(false);
        SetHighlighted(false);
    }

    private void HandleClick()
    {
        if (button.interactable) onSelected?.Invoke(symbolIndex);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(HandleClick);
    }
}
