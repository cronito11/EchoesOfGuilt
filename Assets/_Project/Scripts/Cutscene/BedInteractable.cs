using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class BedInteractable : MonoBehaviour
{
    [SerializeField] private BetweenLevelController controller;
    [SerializeField] private GameObject prompt;
    [SerializeField] private InputActionReference interactAction;

    private bool playerInside;
    private bool used;
    private void OnEnable()
    {
        if (interactAction != null) interactAction.action.Enable();
    }

    private void OnDisable()
    {
        if (interactAction != null) interactAction.action.Disable();
    }

    private void Awake()
    {
        if (prompt != null)
            prompt.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player"))
            return;

        playerInside = true;
        if (prompt != null)
            prompt.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = false;
        if (prompt != null)
            prompt.SetActive(false);
    }

    private void Update()
    {
        //timeScale is 0 while the pause menu is open.
        if (!playerInside || used || Time.timeScale <= 0f)
            return;

        if (interactAction == null || !interactAction.action.WasPressedThisFrame())
        {
            return;
            
        }
        used = true;
        playerInside = false;
        if (prompt != null)
            prompt.SetActive(false);

        controller.Sleep();
    }
}