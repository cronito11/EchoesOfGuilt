public readonly struct PickupContext
{
    public IHealable Health { get; }
    public ISanityModifiable Sanity { get; }
    public IScoreService Score { get; }

    public PickupContext(IHealable health, ISanityModifiable sanity, IScoreService score)
    {
        Health = health;
        Sanity = sanity;
        Score = score;
    }
}
