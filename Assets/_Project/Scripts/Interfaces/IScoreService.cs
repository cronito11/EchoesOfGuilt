public interface IScoreService
{
    void AddScore(int amount);
    void AddBossClearScore();
    void AddFragmentScore(string fragmentId);
    void AddPanicBonus();
    void RegisterEncounterTime(float seconds);
}
