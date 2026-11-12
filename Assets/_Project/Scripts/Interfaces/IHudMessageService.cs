public interface IHudMessageService
{
    void Show(string message);
    void Show(string message, float duration);
    void Clear();
}
