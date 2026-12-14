/*
 * Program:        Echoes of Guilt
 * File:           BetweenLevelController.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-11
 * Description:    Between-level rest scene: applies carried-over stats, restores sanity when the player rests,
 *                 then loads the next scene.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 *   2026-12-11  Ernest Kukurudziak  stop healing after sleeping in bed, stop loosing sanity in that scene and add "next" blinking prompt on cutscene textboxes
 */
using System.Collections;
using UnityEngine;
using VContainer;


/// <summary>Between-level rest scene: restores sanity, saves the player's stats and loads the next scene.</summary>
public class BetweenLevelController : MonoBehaviour
{
    [SerializeField] private float restoreDelay = 1f;
    [Tooltip("Editor testing only: used when RunProgress has no value.")]
    [SerializeField] private string debugBeatenLevel = "Level1Scene";

    private LevelCatalog levelCatalog;
    private RunProgress progress;
    private PlayerCarryOver carryOver;
    private IGameSceneManager sceneManager;
    private PlayerController player;
    private bool used;

    // VContainer calls this after creation (External Code: VContainer).
    /// <summary>Receives the level catalog, run progress, carry-over stats, scene manager and player.</summary>
    [Inject]
    public void Construct(LevelCatalog levelCatalog, RunProgress progress,
        PlayerCarryOver carryOver, IGameSceneManager sceneManager, PlayerController player)
    {
        this.levelCatalog = levelCatalog;
        this.progress = progress;
        this.carryOver = carryOver;
        this.sceneManager = sceneManager;
        this.player = player;
    }

    private string BeatenLevel =>
        string.IsNullOrEmpty(progress.LastBeatenLevel) ? debugBeatenLevel : progress.LastBeatenLevel;

    /// <summary>Applies the health and sanity carried over from the previous level.</summary>
    private void Start()
    {
        string next = levelCatalog.GetNextLevel(BeatenLevel);
        if (next != null && carryOver.TryGet(next, out float h, out float s))
        {
            player.Health.Add(h - player.Health.Current);
            player.Sanity.Add(s - player.Sanity.Current);
        }
    }

    /// <summary>Starts resting once.</summary>
    public void Sleep()
    {
        if (!used) StartCoroutine(SleepRoutine());
    }

    /// <summary>Refills sanity, saves health and sanity for the next level, then loads the next scene.</summary>
    private IEnumerator SleepRoutine()
    {
        used = true;
        player.enabled = false;
        // Sleeping restores sanity only; health carries over unchanged.
        player.Sanity.Add(player.Sanity.Maximum - player.Sanity.Current);
        yield return new WaitForSeconds(restoreDelay);

        string next = levelCatalog.GetNextLevel(BeatenLevel);
        if (next != null)
            carryOver.Set(next, player.Health.Current, player.Sanity.Current);

        sceneManager.LoadScene(levelCatalog.GetAfterRestScene(BeatenLevel));
    }
}