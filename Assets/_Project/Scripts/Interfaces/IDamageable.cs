public interface IDamageable
{
    Faction Faction { get; }
    void TakeDamage(float amount);
}
