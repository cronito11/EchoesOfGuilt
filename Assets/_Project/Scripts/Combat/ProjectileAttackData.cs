using UnityEngine;

[CreateAssetMenu(menuName = "Game/Combat/Projectile Attack")]
public class ProjectileAttackData : ScriptableObject
{
    public ProjectileBase prefab;
    public float damage = 1f;
    public float speed = 10f;
    public float lifetime = 3f;
    public float cooldown = 0.2f;
    public int penetrationCount;
    public float sanityDamage;
}
