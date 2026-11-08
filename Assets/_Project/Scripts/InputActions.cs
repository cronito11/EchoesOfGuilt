using System;
using UnityEngine.InputSystem;

[Serializable]
public struct InputActions
{
    public InputActionReference MoveAction;
    public InputActionReference JumpAction;
    public InputActionReference DashAction;
    public InputActionReference ShootAction;
    public InputActionReference CrouchAction;
}
