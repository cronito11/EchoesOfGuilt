/*
 * Program:        Echoes of Guilt
 * File:           PlayerPickupCollector.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-02
 * Description:    Lets the player collect any IPickup it touches.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-01  Siying Li      Add Scoring
 *   2026-12-02  Siying Li      Pickup sounds
 */
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects the score service.
using VContainer;

/// <summary>Collects pickups when the player's trigger touches them.</summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerPickupCollector : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;

    private PickupContext context;

    private IScoreService scoreService;

    // VContainer calls this after creation.
    /// <summary>Receives the score service.</summary>
    [Inject]
    public void Construct(IScoreService scoreService)
    {
        this.scoreService = scoreService;
    }

    /// <summary>Builds the pickup context from the PlayerController.</summary>
    private void Start()
    {
        var player = GetComponent<PlayerController>();
        context = new PickupContext(player, player, scoreService);
    }

    /// <summary>Tries to collect whatever the player touched.</summary>
    private void OnTriggerEnter(Collider other) => Pickup(other.gameObject);

    /// <summary>Collects the target if it is a pickup.</summary>
    private void Pickup(GameObject target)
    {
        Debug.Log($"PlayerPickupCollector: Attempting to collect pickup from {target.name}");
        if (target.TryGetComponent<IPickup>(out var pickup) && pickup.Collect(context))
            PlayCollectSfx(pickup.CollectSfx);
    }

    /// <summary>Plays a pickup sound.</summary>
    private void PlayCollectSfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }
}
