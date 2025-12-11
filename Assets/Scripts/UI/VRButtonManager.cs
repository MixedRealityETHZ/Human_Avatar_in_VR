using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;

public class VRButtonManager : MonoBehaviour
{
    public enum ButtonFunction
    {
        None,
        ToggleObjectVisibility,
        LoadNextLevel,
        LoadSpecificLevel,
        QuitApplication,
        RestartCurrentLevel
    }

    [System.Serializable]
    public class ButtonAction
    {
        [Tooltip("Enable this button action")]
        public bool enabled = false;

        [Tooltip("What should this button do?")]
        public ButtonFunction function = ButtonFunction.None;

        [Header("Function-Specific Settings")]
        [Tooltip("For ToggleObjectVisibility: The object to show/hide")]
        public GameObject targetObject;

        [Tooltip("For LoadSpecificLevel: Which level index to load")]
        public int levelIndex = 0;
    }

    [Header("VR Button Assignments")]
    [Tooltip("A button (Right controller primary)")]
    public ButtonAction aButton;
    [Tooltip("B button (Right controller secondary)")]
    public ButtonAction bButton;
    [Tooltip("X button (Left controller primary)")]
    public ButtonAction xButton;
    [Tooltip("Y button (Left controller secondary)")]
    public ButtonAction yButton;
    [Tooltip("Right trigger")]
    public ButtonAction rightTrigger;
    [Tooltip("Left trigger")]
    public ButtonAction leftTrigger;
    [Tooltip("Right grip")]
    public ButtonAction rightGrip;
    [Tooltip("Left grip")]
    public ButtonAction leftGrip;

    [Header("General Settings")]
    [Tooltip("Prevent button actions while Space or Enter is held")]
    public bool blockOnSpaceOrEnter = true;
    [Tooltip("Trigger threshold (0-1) for trigger buttons")]
    [Range(0f, 1f)]
    public float triggerThreshold = 0.9f;

    private bool aPrev, bPrev, xPrev, yPrev;
    private bool rightTriggerPrev, leftTriggerPrev, rightGripPrev, leftGripPrev;

    void Update()
    {
        if (blockOnSpaceOrEnter && IsSpaceOrEnterPressed())
            return;

        UnityEngine.XR.InputDevice rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        UnityEngine.XR.InputDevice leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        bool aNow = GetButtonState(rightController, CommonUsages.primaryButton);
        bool bNow = GetButtonState(rightController, CommonUsages.secondaryButton);
        bool xNow = GetButtonState(leftController, CommonUsages.primaryButton);
        bool yNow = GetButtonState(leftController, CommonUsages.secondaryButton);
        bool rightTriggerNow = GetTriggerState(rightController, CommonUsages.triggerButton);
        bool leftTriggerNow = GetTriggerState(leftController, CommonUsages.triggerButton);
        bool rightGripNow = GetButtonState(rightController, CommonUsages.gripButton);
        bool leftGripNow = GetButtonState(leftController, CommonUsages.gripButton);

        if (PressedThisFrame(aNow, ref aPrev)) ExecuteAction(aButton);
        if (PressedThisFrame(bNow, ref bPrev)) ExecuteAction(bButton);
        if (PressedThisFrame(xNow, ref xPrev)) ExecuteAction(xButton);
        if (PressedThisFrame(yNow, ref yPrev)) ExecuteAction(yButton);
        if (PressedThisFrame(rightTriggerNow, ref rightTriggerPrev)) ExecuteAction(rightTrigger);
        if (PressedThisFrame(leftTriggerNow, ref leftTriggerPrev)) ExecuteAction(leftTrigger);
        if (PressedThisFrame(rightGripNow, ref rightGripPrev)) ExecuteAction(rightGrip);
        if (PressedThisFrame(leftGripNow, ref leftGripPrev)) ExecuteAction(leftGrip);

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.wasPressedThisFrame) ExecuteAction(aButton);
            if (Keyboard.current.bKey.wasPressedThisFrame) ExecuteAction(bButton);
            if (Keyboard.current.xKey.wasPressedThisFrame) ExecuteAction(xButton);
            if (Keyboard.current.yKey.wasPressedThisFrame) ExecuteAction(yButton);
        }
    }

    bool IsSpaceOrEnterPressed()
    {
        return Keyboard.current != null &&
               (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed);
    }

    bool GetButtonState(UnityEngine.XR.InputDevice device, InputFeatureUsage<bool> button)
    {
        if (!device.isValid) return false;
        bool state;
        return device.TryGetFeatureValue(button, out state) && state;
    }

    bool GetTriggerState(UnityEngine.XR.InputDevice device, InputFeatureUsage<bool> button)
    {
        if (!device.isValid) return false;

        // Try to get trigger as a float value first (analog trigger)
        float triggerValue;
        if (device.TryGetFeatureValue(CommonUsages.trigger, out triggerValue))
        {
            return triggerValue >= triggerThreshold;
        }

        // Fallback to boolean trigger button
        bool state;
        return device.TryGetFeatureValue(button, out state) && state;
    }

    bool PressedThisFrame(bool now, ref bool prev)
    {
        bool pressed = now && !prev;
        prev = now;
        return pressed;
    }

    void ExecuteAction(ButtonAction action)
    {
        if (!action.enabled || action.function == ButtonFunction.None)
            return;

        switch (action.function)
        {
            case ButtonFunction.ToggleObjectVisibility:
                ToggleObjectVisibility(action.targetObject);
                break;
            case ButtonFunction.LoadNextLevel:
                LoadNextLevel();
                break;
            case ButtonFunction.LoadSpecificLevel:
                LoadSpecificLevel(action.levelIndex);
                break;
            case ButtonFunction.QuitApplication:
                QuitApplication();
                break;
            case ButtonFunction.RestartCurrentLevel:
                RestartCurrentLevel();
                break;
        }
    }

    // ===== PUBLIC METHODS FOR UI BUTTON OnClick EVENTS =====

    /// <summary>
    /// Toggle visibility of a GameObject
    /// </summary>
    public void ToggleObjectVisibility(GameObject target)
    {
        if (target == null)
        {
            Debug.LogWarning("Target object is null");
            return;
        }

        target.SetActive(!target.activeSelf);
        Debug.Log($"{target.name}: {(target.activeSelf ? "Visible" : "Hidden")}");
    }

    /// <summary>
    /// Show a GameObject
    /// </summary>
    public void ShowObject(GameObject target)
    {
        if (target != null)
        {
            target.SetActive(true);
            Debug.Log($"{target.name}: Shown");
        }
    }

    /// <summary>
    /// Hide a GameObject
    /// </summary>
    public void HideObject(GameObject target)
    {
        if (target != null)
        {
            target.SetActive(false);
            Debug.Log($"{target.name}: Hidden");
        }
    }

    /// <summary>
    /// Load the next level in build order
    /// </summary>
    public void LoadNextLevel()
    {
        var loader = FindObjectOfType<LevelLoader>();
        if (loader == null)
        {
            Debug.LogWarning("No LevelLoader found in scene");
            return;
        }

        loader.LoadNextLevel();
        Debug.Log("Loading next level");
    }

    /// <summary>
    /// Load a specific level by index
    /// </summary>
    public void LoadSpecificLevel(int index)
    {
        var loader = FindObjectOfType<LevelLoader>();
        if (loader == null)
        {
            Debug.LogWarning("No LevelLoader found in scene");
            return;
        }

        loader.LoadIndexLevel(index);
        Debug.Log($"Loading level {index}");
    }

    /// <summary>
    /// Restart the current level
    /// </summary>
    public void RestartCurrentLevel()
    {
        int currentSceneIndex = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        UnityEngine.SceneManagement.SceneManager.LoadScene(currentSceneIndex);
        Debug.Log("Restarting current level");
    }

    /// <summary>
    /// Quit the application
    /// </summary>
    public void QuitApplication()
    {
        Debug.Log("Quitting application");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}