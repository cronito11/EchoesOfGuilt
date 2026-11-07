using UnityEngine;

public sealed class LinearProjectile : ProjectileBase
{
    protected override void Move(float deltaTime)
    {
        body.MovePosition(body.position + transform.right * Speed * deltaTime);
    }
}
