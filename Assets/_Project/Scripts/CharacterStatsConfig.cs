using UnityEngine;

[CreateAssetMenu(menuName = "Game/Character Stats")]
public class CharacterStatsConfig : ScriptableObject
{
    public Stats BaseStats;
    public InputActions InputActions;
}

