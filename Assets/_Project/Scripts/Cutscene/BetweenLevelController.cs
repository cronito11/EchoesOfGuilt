using System.Collections;
using UnityEngine;
using VContainer;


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

    private void Start()
    {
        string next = levelCatalog.GetNextLevel(BeatenLevel);
        if (next != null && carryOver.TryGet(next, out float h, out float s))
        {
            player.Health.Add(h - player.Health.Current);
            player.Sanity.Add(s - player.Sanity.Current);
        }
    }

    public void Sleep()
    {
        if (!used) StartCoroutine(SleepRoutine());
    }

    private IEnumerator SleepRoutine()
    {
        used = true;
        player.enabled = false;
        player.Health.Add(player.Health.Maximum - player.Health.Current);
        player.Sanity.Add(player.Sanity.Maximum - player.Sanity.Current);
        yield return new WaitForSeconds(restoreDelay);

        string next = levelCatalog.GetNextLevel(BeatenLevel);
        if (next != null)
            carryOver.Set(next, player.Health.Current, player.Sanity.Current);

        sceneManager.LoadScene(levelCatalog.GetAfterRestScene(BeatenLevel));
    }
}