using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 100f;
    [SerializeField] private Transform xrRig; // Assign your MRTK XR Rig here

    void Update()
    {
        // Check if any menu is open (any trigger is pressed)
        if (IsAnyMenuOpen())
        {
            return; // Don't allow movement when menu is open
        }

        // Get position input (WASD + left joystick)
        Vector2 positionInput = GetPositionInput();

        // Get rotation input (Arrows + right joystick)
        Vector2 rotationInput = GetRotationInput();

        // Handle position movement
        if (positionInput.sqrMagnitude > 0.01f)
        {
            // Normalize if magnitude > 1
            if (positionInput.sqrMagnitude > 1f)
                positionInput.Normalize();

            // Get camera forward and right directions (only on XZ plane)
            Transform cameraTransform = Camera.main.transform;
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;

            // Flatten to XZ plane
            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();

            // Calculate movement direction
            Vector3 moveDirection = (forward * positionInput.y + right * positionInput.x);

            // Move the XR Rig
            if (xrRig != null)
            {
                xrRig.position += moveDirection * moveSpeed * Time.deltaTime;
            }
            else
            {
                Debug.LogWarning("XR Rig reference is missing!");
            }
        }

        // Handle rotation
        if (rotationInput.sqrMagnitude > 0.01f)
        {
            if (xrRig != null)
            {
                // Horizontal rotation (left/right)
                float yawRotation = rotationInput.x * rotationSpeed * Time.deltaTime;
                xrRig.Rotate(0, yawRotation, 0, Space.World);

                // Vertical rotation (up/down) - rotate around local right axis
                float pitchRotation = -rotationInput.y * rotationSpeed * Time.deltaTime;
                xrRig.Rotate(pitchRotation, 0, 0, Space.Self);
            }
        }
    }

    bool IsAnyMenuOpen()
    {
        bool menuOpen = false;

        // Check keyboard triggers
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed)
                menuOpen = true;
        }

        // Check VR triggers
        if (Gamepad.current != null)
        {
            if (Gamepad.current.leftTrigger.isPressed || Gamepad.current.rightTrigger.isPressed)
                menuOpen = true;
        }

        return menuOpen;
    }

    Vector2 GetPositionInput()
    {
        Vector2 input = Vector2.zero;

        // WASD keys
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) input.y += 1;
            if (Keyboard.current.sKey.isPressed) input.y -= 1;
            if (Keyboard.current.dKey.isPressed) input.x += 1;
            if (Keyboard.current.aKey.isPressed) input.x -= 1;
        }

        // Left joystick
        if (Gamepad.current != null)
        {
            Vector2 leftStick = Gamepad.current.leftStick.ReadValue();
            input += leftStick;
        }

        return input;
    }

    Vector2 GetRotationInput()
    {
        Vector2 input = Vector2.zero;

        // Arrow keys
        if (Keyboard.current != null)
        {
            if (Keyboard.current.upArrowKey.isPressed) input.y += 1;
            if (Keyboard.current.downArrowKey.isPressed) input.y -= 1;
            if (Keyboard.current.rightArrowKey.isPressed) input.x += 1;
            if (Keyboard.current.leftArrowKey.isPressed) input.x -= 1;
        }

        // Right joystick
        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            input += rightStick;
        }

        return input;
    }
}