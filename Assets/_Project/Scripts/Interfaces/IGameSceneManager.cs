public interface IGameSceneManager
{
    bool IsTransitioning { get; }

    bool LoadScene(string sceneName);
}