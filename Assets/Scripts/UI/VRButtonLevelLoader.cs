using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;

public class VRButtonLevelLoader : MonoBehaviour
{
    [System.Serializable]
    public class ButtonAction
    {
        public bool enabled;
        public bool loadSpecificIndex;
        public int levelIndex;
    }

    public ButtonAction A_Action;
    public ButtonAction B_Action;
    public ButtonAction X_Action;
    public ButtonAction Y_Action;

    bool aPrev, bPrev, xPrev, yPrev;

    void Update()
    {
        // force XR InputDevice
        UnityEngine.XR.InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        UnityEngine.XR.InputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        bool aNow = GetButtonState(right, CommonUsages.primaryButton);   // A
        bool bNow = GetButtonState(right, CommonUsages.secondaryButton); // B
        bool xNow = GetButtonState(left, CommonUsages.primaryButton);   // X
        bool yNow = GetButtonState(left, CommonUsages.secondaryButton); // Y

        if (PressedThisFrame(aNow, ref aPrev)) HandleAction(A_Action);
        if (PressedThisFrame(bNow, ref bPrev)) HandleAction(B_Action);
        if (PressedThisFrame(xNow, ref xPrev)) HandleAction(X_Action);
        if (PressedThisFrame(yNow, ref yPrev)) HandleAction(Y_Action);

        // keyboard fallback
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.wasPressedThisFrame) HandleAction(A_Action);
            if (Keyboard.current.bKey.wasPressedThisFrame) HandleAction(B_Action);
            if (Keyboard.current.xKey.wasPressedThisFrame) HandleAction(X_Action);
            if (Keyboard.current.yKey.wasPressedThisFrame) HandleAction(Y_Action);
        }
    }

    // explicitly use XR.InputDevice so Unity stops crying
    bool GetButtonState(UnityEngine.XR.InputDevice device, InputFeatureUsage<bool> button)
    {
        if (!device.isValid) return false;
        bool state;
        return device.TryGetFeatureValue(button, out state) && state;
    }

    bool PressedThisFrame(bool now, ref bool prev)
    {
        bool pressed = now && !prev;
        prev = now;
        return pressed;
    }

    void HandleAction(ButtonAction act)
    {
        if (!act.enabled) return;

        var loader = FindObjectOfType<LevelLoader>();
        if (loader == null)
        {
            Debug.LogWarning("No LevelLoader found");
            return;
        }

        if (act.loadSpecificIndex)
            loader.LoadIndexLevel(act.levelIndex);
        else
            loader.LoadNextLevel();
    }
}
