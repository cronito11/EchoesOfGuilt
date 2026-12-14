/*
 * Program:        Echoes of Guilt
 * File:           BedInteractable.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    Bed in the between-level scene: shows a prompt when the player is near and starts resting on
 *                 Interact.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Bed in the between-level scene; the player presses Interact near it to rest.</summary>
[RequireComponent(typeof(Collider))]
public class BedInteractable : MonoBehaviour
{
    [SerializeField] private BetweenLevelController controller;
    // GUI: prompt shown while the player stands next to the bed.
    [SerializeField] private GameObject prompt;
    [SerializeField] private InputActionReference interactAction;

    private bool playerInside;
    private bool used;
    /// <summary>Enables the interact action.</summary>
    private void OnEnable()
    {
        if (interactAction != null) interactAction.action.Enable();
    }

    /// <summary>Disables the interact action.</summary>
    private void OnDisable()
    {
        if (interactAction != null) interactAction.action.Disable();
    }

    /// <summary>Hides the prompt at start.</summary>
    private void Awake()
    {
        if (prompt != null)
            prompt.SetActive(false);
    }

    /// <summary>Shows the prompt when the player walks up to the bed.</summary>
    private void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player"))
            return;

        playerInside = true;
        if (prompt != null)
            prompt.SetActive(true);
    }

    /// <summary>Hides the prompt when the player walks away.</summary>
    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = false;
        if (prompt != null)
            prompt.SetActive(false);
    }

    /// <summary>Starts resting when Interact is pressed near the bed.</summary>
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