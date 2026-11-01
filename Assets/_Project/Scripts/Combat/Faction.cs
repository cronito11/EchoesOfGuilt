public enum Faction
{
    Player,
    Enemy,
    Neutral
}

public static class FactionRules
{
    public static bool IsHostile(Faction attacker, Faction target)
    {
        return attacker != target;
    }
}
