public interface ISubject<t>
{
    void Register(IObserver<t> observer);
    void Unregister(IObserver<t> observer);
    void Notify(t data);
}