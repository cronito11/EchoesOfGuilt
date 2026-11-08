using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class SequenceButton : MonoBehaviour
{
    [SerializeField] private Image symbolImage;

    private Button button;
    private int symbolIndex;
    private Action<int> onSelected;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    public void Configure(
        Sprite sprite,
        int index,
        Action<int> onSelected)
    {
        symbolImage.sprite = sprite;
        symbolImage.preserveAspect = true;

        symbolIndex = index;
        this.onSelected = onSelected;
    }

    public void SetInteractable(bool interactable)
    {
        button.interactable = interactable;
    }

    public void Clear()
    {
        onSelected = null;
        SetInteractable(false);
    }

    private void HandleClick()
    {
        onSelected?.Invoke(symbolIndex);
    }

    private void OnDestroy()
    {
        button.onClick.RemoveListener(HandleClick);
    }
}