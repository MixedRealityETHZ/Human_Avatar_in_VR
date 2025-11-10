using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

public class HideObjectOnB : MonoBehaviour
{
    [SerializeField] private GameObject targetObject;

    private bool isHidden = false;
    private bool bButtonWasPressed = false;

    void Update()
    {
        if (targetObject == null) return;

        bool spaceOrEnterPressed = false;
        if (Keyboard.current != null)
        {
            spaceOrEnterPressed = Keyboard.current.spaceKey.isPressed ||
                                  Keyboard.current.enterKey.isPressed;
        }

        if (spaceOrEnterPressed)
        {
            return;
        }

        bool bPressed = false;

        // Check for keyboard B press (new Input System)
        if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
        {
            bPressed = true;
        }

        // Check for Meta Quest 3 controller B button
        // B button is on the right controller
        InputDevice rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (rightController.isValid)
        {
            bool bButtonState;
            if (rightController.TryGetFeatureValue(CommonUsages.secondaryButton, out bButtonState))
            {
                // Only register press on button down (not held)
                if (bButtonState && !bButtonWasPressed)
                {
                    bPressed = true;
                }
                bButtonWasPressed = bButtonState;
            }
        }

        // Toggle visibility when B is pressed
        if (bPressed)
        {
            ToggleObject();
        }
    }

    void ToggleObject()
    {
        isHidden = !isHidden;
        targetObject.SetActive(!isHidden);
        Debug.Log(isHidden ? "Object hidden" : "Object visible");
    }
}