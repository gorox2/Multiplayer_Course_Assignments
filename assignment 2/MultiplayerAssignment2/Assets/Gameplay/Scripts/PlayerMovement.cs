
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private PlayerCharacter playerCharacter;

    [Header("Movement Settings")]

    [SerializeField]
    private float moveSpeed = 5f;

    [SerializeField]
    private float rotationSpeed = 720f;

    [SerializeField]
    private CharacterController controller;


    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (playerCharacter.IsGameplayInputBlocked)
            return;

        Vector3 movement = GetMovementInput();

        if (movement == Vector3.zero)
            return;

        Move(movement);
        Rotate(movement);
    }

    private Vector3 GetMovementInput()
    {
        Vector3 movement = Vector3.zero;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return movement;

        if (keyboard.wKey.isPressed)
            movement += Vector3.forward;

        if (keyboard.sKey.isPressed)
            movement += Vector3.back;

        if (keyboard.aKey.isPressed)
            movement += Vector3.left;

        if (keyboard.dKey.isPressed)
            movement += Vector3.right;

        return movement.normalized;
    }

    private void Move(Vector3 movement)
    {
        controller.Move(movement * moveSpeed * Runner.DeltaTime);
    }

    private void Rotate(Vector3 movement)
    {
        Quaternion targetRotation = Quaternion.LookRotation(movement);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Runner.DeltaTime);
    }
}
