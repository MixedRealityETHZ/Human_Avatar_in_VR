using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

/// <summary>
/// Attach this to your XR Ray Interactor GameObject.
/// Automatically sends haptic feedback when selecting interactable objects.
/// </summary>
public class RayInteractorHaptics : MonoBehaviour
{
    public enum HandSide { Left, Right }

    [Header("Hand Configuration")]
    [SerializeField] private HandSide handSide = HandSide.Left;

    [Header("Haptic Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float selectStrength = 0.3f;

    [Range(0.01f, 0.5f)]
    [SerializeField] private float selectDuration = 0.1f;

    [Header("Optional: Custom Haptics on Hover")]
    [SerializeField] private bool hapticsOnHover = false;

    [Range(0f, 1f)]
    [SerializeField] private float hoverStrength = 0.1f;

    [Range(0.01f, 0.5f)]
    [SerializeField] private float hoverDuration = 0.05f;

    private UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor rayInteractor;
    private XRNode controllerNode;

    void Awake()
    {
        rayInteractor = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>();

        if (rayInteractor == null)
        {
            Debug.LogError($"RayInteractorHaptics on '{gameObject.name}' requires an XRRayInteractor component!");
            return;
        }

        // Set the controller node based on hand side
        controllerNode = handSide == HandSide.Left ? XRNode.LeftHand : XRNode.RightHand;

        // Subscribe to interaction events
        rayInteractor.selectEntered.AddListener(OnSelectEntered);

        if (hapticsOnHover)
        {
            rayInteractor.hoverEntered.AddListener(OnHoverEntered);
        }
    }

    void OnDestroy()
    {
        if (rayInteractor != null)
        {
            rayInteractor.selectEntered.RemoveListener(OnSelectEntered);
            if (hapticsOnHover)
            {
                rayInteractor.hoverEntered.RemoveListener(OnHoverEntered);
            }
        }
    }

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        SendHapticImpulse(selectStrength, selectDuration);
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        SendHapticImpulse(hoverStrength, hoverDuration);
    }

    void SendHapticImpulse(float amplitude, float time)
    {
        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);

        if (controller.isValid)
        {
            controller.SendHapticImpulse(0, amplitude, time);
        }
    }

    /// <summary>
    /// Manually trigger haptic feedback with custom parameters.
    /// Can be called from other scripts or events.
    /// </summary>
    public void TriggerHaptic(float strength, float duration)
    {
        SendHapticImpulse(strength, duration);
    }

    /// <summary>
    /// Trigger haptic with default select settings
    /// </summary>
    public void TriggerHaptic()
    {
        SendHapticImpulse(selectStrength, selectDuration);
    }
}
