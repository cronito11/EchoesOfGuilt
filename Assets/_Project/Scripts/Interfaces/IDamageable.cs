public interface IDamageable
{
    Faction Faction { get; }
    bool IsInvulnerable { get; }
    void TakeDamage(float amount);
}
