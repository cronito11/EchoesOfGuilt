using UnityEngine;

public sealed class LinearProjectile : ProjectileBase
{
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    protected override void Move(float deltaTime)
    {
        body.MovePosition(body.position + transform.forward * Speed * deltaTime);
    }
}
