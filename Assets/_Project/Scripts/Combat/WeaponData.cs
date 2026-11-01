using UnityEngine;

[CreateAssetMenu(menuName = "Game/Combat/Weapon")]
public class WeaponData : ScriptableObject
{
    public ProjectileAttackData normalAttack;
    public ProjectileAttackData chargedAttack;
    public float chargeThreshold = 0.5f;
}
