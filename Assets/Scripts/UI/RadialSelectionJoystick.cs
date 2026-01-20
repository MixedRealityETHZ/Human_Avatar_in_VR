using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

public class RadialSelectionJoystick : MonoBehaviour
{
    public enum HandSide { Left, Right }

    [Header("Hand Configuration")]
    [SerializeField] private HandSide handSide = HandSide.Left;

    [Header("References")]
    [SerializeField] private AnimationController animationController;
    [SerializeField] private MaterialController textureController;
    public GameObject radialPrefab;
    public Transform radialPartCanvas;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openMenuSound;
    [SerializeField] private AudioClip selectionChangeSound;
    [SerializeField] private AudioClip closeMenuSound;

    [Header("UI settings")]
    public Color highlightColor = new Color(0.133f, 0.341f, 0.478f); // #22577A
    public Color normalColor = new Color(0.533f, 0.812f, 1f);
    public Color shadowColor = new Color(0.133f, 0.341f, 0.478f, 0.5f); // Shadow/aura color

    [Header("Highlight Settings")]
    public float highlightScaleMultiplier = 1.2f;

    [Header("Joystick Settings")]
    [Tooltip("Joystick threshold to open menu and detect selection")]
    public float joystickThreshold = 0.3f;

    [Header("Text Settings")]
    public TMP_FontAsset font;

    private int selectedIndex = -1;
    private int itemNum = 0;
    private List<GameObject> spawnedItems = new List<GameObject>();
    private List<GameObject> spawnedTexts = new List<GameObject>();

    // UI configuration
    private float spacing = 1;
    private float textRadiusRatio = 0.8f;
    private float fontSize = 24f;
    private Color textColor = Color.white;

    private bool joystickWasActive = false;
    private bool menuIsOpen = false;
    private bool joystickButtonWasPressed = false;

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        UpdateItemCount();
    }

    private int GetItemCount()
    {
        if (handSide == HandSide.Left)
        {
            return animationController != null ? animationController.GetAnimationCount() : 0;
        }
        else
        {
            return textureController != null ? textureController.GetMaterialCount() : 0;
        }
    }

    private void UpdateItemCount()
    {
        itemNum = GetItemCount();
        if (itemNum == 0)
        {
            Debug.LogWarning($"[{handSide}] Item count is 0! Make sure the controller has items assigned.");
        }
        else
        {
            Debug.Log($"[{handSide}] RadialSelectionJoystick initialized with {itemNum} items");
        }
    }

    void Update()
    {
        // Check for joystick button click (pressing down on the stick)
        CheckJoystickButtonClick();

        Vector2 inputDir = GetJoystickInput();
        float inputMagnitude = inputDir.magnitude;
        bool joystickIsActive = inputMagnitude > joystickThreshold;

        // Joystick just activated - show menu
        if (joystickIsActive && !joystickWasActive)
        {
            Debug.Log($"[{handSide} Joystick] Menu OPENING - Input: {inputDir}, Magnitude: {inputMagnitude:F3}");
            SpawnRadialPart();
            SetMenuVisible(true);
            menuIsOpen = true;
            PlaySound(openMenuSound);
        }

        // Joystick just released - hide menu and confirm selection
        if (!joystickIsActive && joystickWasActive)
        {
            Debug.Log($"[{handSide} Joystick] Menu CLOSING - Input: {inputDir}, Magnitude: {inputMagnitude:F3}");
            PlaySound(closeMenuSound);
            SetMenuVisible(false);
            menuIsOpen = false;

            if (selectedIndex != -1)
            {
                ConfirmSelection(selectedIndex);
            }
            selectedIndex = -1;
        }

        // Update joystick state
        joystickWasActive = joystickIsActive;

        // Handle selection while menu is open
        if (menuIsOpen)
        {
            HandleSelection(inputDir, inputMagnitude);
        }
    }

    void CheckJoystickButtonClick()
    {
        bool joystickButtonPressed = false;

        // Check for keyboard input (R key to reload for testing)
        if (Keyboard.current != null)
        {
            Key reloadKey = handSide == HandSide.Left ? Key.R : Key.T;
            if (Keyboard.current[reloadKey].isPressed)
            {
                joystickButtonPressed = true;
            }
        }

        // Check for VR joystick button click
        var controllerNode = handSide == HandSide.Left ? XRNode.LeftHand : XRNode.RightHand;
        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);

        if (controller.isValid)
        {
            bool buttonValue;
            if (controller.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out buttonValue))
            {
                if (buttonValue)
                {
                    joystickButtonPressed = true;
                }
            }
        }

        // Detect button press (not held)
        if (joystickButtonPressed && !joystickButtonWasPressed)
        {
            OnJoystickButtonPressed();
        }

        joystickButtonWasPressed = joystickButtonPressed;
    }

    void OnJoystickButtonPressed()
    {
        Debug.Log($"[{handSide} Joystick] Button CLICKED - Reloading animation and resetting position");

        // Reload animation when either joystick is clicked
        if (handSide == HandSide.Left && animationController != null)
        {
            animationController.ReloadCurrentAnimation();
        }
        else if (handSide == HandSide.Right && animationController != null)
        {
            // Right joystick also reloads the animation
            animationController.ReloadCurrentAnimation();
        }
        else
        {
            Debug.LogWarning($"[{handSide} Joystick] AnimationController reference is missing!");
        }
    }

    Vector2 GetJoystickInput()
    {
        Vector2 inputDir = Vector2.zero;

        // VR joystick based on hand side (prioritize VR input)
        var controllerNode = handSide == HandSide.Left ? XRNode.LeftHand : XRNode.RightHand;
        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);

        bool hasVRInput = false;
        if (controller.isValid)
        {
            Vector2 joystickInput;
            if (controller.TryGetFeatureValue(CommonUsages.primary2DAxis, out joystickInput))
            {
                inputDir = joystickInput;
                // Consider it VR input if magnitude is above a small threshold
                hasVRInput = joystickInput.magnitude > 0.01f;
            }
        }

        // Only use keyboard input as fallback when no VR input is detected
        // Obviously this is only for testing without VR hardware
        if (!hasVRInput && Keyboard.current != null)
        {
            if (handSide == HandSide.Left)
            {
                // left hand keys: QWEADZXC
                if (Keyboard.current.wKey.isPressed) inputDir.y += 1;
                if (Keyboard.current.xKey.isPressed) inputDir.y -= 1;
                if (Keyboard.current.dKey.isPressed) inputDir.x += 1;
                if (Keyboard.current.aKey.isPressed) inputDir.x -= 1;

                if (Keyboard.current.qKey.isPressed) inputDir += new Vector2(-1, 1);
                if (Keyboard.current.eKey.isPressed) inputDir += new Vector2(1, 1);
                if (Keyboard.current.zKey.isPressed) inputDir += new Vector2(-1, -1);
                if (Keyboard.current.cKey.isPressed) inputDir += new Vector2(1, -1);
            }
            else
            {
                // right hand keys: YUIHKBNM
                if (Keyboard.current.uKey.isPressed) inputDir.y += 1;
                if (Keyboard.current.nKey.isPressed) inputDir.y -= 1;
                if (Keyboard.current.kKey.isPressed) inputDir.x += 1;
                if (Keyboard.current.hKey.isPressed) inputDir.x -= 1;

                if (Keyboard.current.yKey.isPressed) inputDir += new Vector2(-1, 1);
                if (Keyboard.current.iKey.isPressed) inputDir += new Vector2(1, 1);
                if (Keyboard.current.bKey.isPressed) inputDir += new Vector2(-1, -1);
                if (Keyboard.current.mKey.isPressed) inputDir += new Vector2(1, -1);
            }
        }

        return inputDir;
    }

    void SetMenuVisible(bool visible)
    {
        radialPartCanvas.gameObject.SetActive(visible);
    }

    public void SpawnRadialPart()
    {
        // Update item count in case it changed
        UpdateItemCount();

        foreach (var item in spawnedItems)
        {
            Destroy(item);
        }
        spawnedItems.Clear();

        foreach (var text in spawnedTexts)
        {
            Destroy(text);
        }
        spawnedTexts.Clear();

        RectTransform canvasRect = radialPartCanvas.GetComponent<RectTransform>();
        float canvasRadius = canvasRect.rect.height / 2f;

        for (int i = 0; i < itemNum; i++)
        {
            float angle = -i * 360f / itemNum + ((360f / itemNum - spacing) / 2f);
            Vector3 radialPartEulerAngle = new Vector3(0, 0, angle);

            GameObject spawnedRadialItem = Instantiate(radialPrefab, radialPartCanvas);
            spawnedRadialItem.transform.position = radialPartCanvas.position;
            spawnedRadialItem.transform.localEulerAngles = radialPartEulerAngle;

            Image img = spawnedRadialItem.GetComponent<Image>();
            img.fillAmount = 1 / (float)itemNum - (spacing / 360);
            img.color = normalColor;

            spawnedItems.Add(spawnedRadialItem);

            // TEXT
            GameObject textObj = new GameObject($"Text_{i}");
            textObj.transform.SetParent(radialPartCanvas, false);

            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
            textComponent.text = (i + 1).ToString();
            textComponent.fontSize = fontSize;
            textComponent.color = textColor;
            textComponent.alignment = TextAlignmentOptions.Center;

            if (font != null)
                textComponent.font = font;

            float centerAngle = i * 360f / itemNum;
            float angleRad = centerAngle * Mathf.Deg2Rad;

            float textRadius = canvasRadius * textRadiusRatio;
            Vector2 textPos = new Vector2(
                Mathf.Sin(angleRad) * textRadius,
                Mathf.Cos(angleRad) * textRadius
            );

            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchoredPosition = textPos;
            textRect.sizeDelta = new Vector2(100, 50);

            // Ensures text doesn't rotate
            textRect.localRotation = Quaternion.identity;

            spawnedTexts.Add(textObj);
        }
    }

    void HandleSelection(Vector2 inputDir, float inputMagnitude)
    {
        if (inputMagnitude > joystickThreshold)
        {
            // Angle of input direction (0 deg = right, 90 deg = up)
            float angle = Mathf.Atan2(inputDir.x, inputDir.y) * Mathf.Rad2Deg;
            if (angle < 0) angle += 360f;

            float anglePerItem = 360f / itemNum;
            int index = Mathf.RoundToInt(angle / anglePerItem) % itemNum;

            Debug.Log($"[{handSide}] InputDir: {inputDir}, Angle: {angle:F1}°, Index: {index}");

            if (index != selectedIndex)
            {
                HighlightItem(index);
                selectedIndex = index;
                PlaySound(selectionChangeSound);
            }
        }
        else if (selectedIndex != -1)
        {
            HighlightItem(-1);
            selectedIndex = -1;
        }
    }

    void HighlightItem(int index)
    {
        if (itemNum == 0) return;
        if (spawnedItems == null || spawnedItems.Count == 0) return;
        if (radialPartCanvas == null) return;

        RectTransform canvasRect = radialPartCanvas.GetComponent<RectTransform>();
        if (canvasRect == null) return;
        float canvasRadius = canvasRect.rect.height / 2f;

        for (int i = 0; i < itemNum; i++)
        {
            // Check if item exists in list
            if (i >= spawnedItems.Count) continue;
            GameObject item = spawnedItems[i];
            if (item == null) continue;
            Image img = item.GetComponent<Image>();
            if (img == null) continue;

            bool isHighlighted = (i == index && index != -1);

            img.color = isHighlighted ? highlightColor : normalColor;

            float targetScale = isHighlighted ? highlightScaleMultiplier : 1f;
            item.transform.localScale = Vector3.one * targetScale;

            if (spawnedTexts != null && i < spawnedTexts.Count)
            {
                GameObject textObj = spawnedTexts[i];
                if (textObj == null) continue;
                RectTransform textRect = textObj.GetComponent<RectTransform>();
                if (textRect == null) continue;

                float centerAngle = i * 360f / itemNum;
                float angleRad = centerAngle * Mathf.Deg2Rad;

                float baseTextRadius = canvasRadius * textRadiusRatio;
                float radiusOffset = isHighlighted ? (canvasRadius * (highlightScaleMultiplier - 1f) * 0.9f) : 0f;
                float finalTextRadius = baseTextRadius + radiusOffset;

                Vector2 textPos = new Vector2(
                    Mathf.Sin(angleRad) * finalTextRadius,
                    Mathf.Cos(angleRad) * finalTextRadius
                );

                textRect.anchoredPosition = textPos;

                TextMeshProUGUI textComponent = textObj.GetComponent<TextMeshProUGUI>();
                if (textComponent != null)
                {
                    float targetFontSize = isHighlighted ? fontSize * highlightScaleMultiplier : fontSize;
                    textComponent.fontSize = targetFontSize;
                }
            }
        }
    }


    void ConfirmSelection(int index)
    {
        Debug.Log($"[{handSide}] Element picked! {index}");

        if (handSide == HandSide.Left)
        {
            if (animationController != null)
            {
                animationController.SelectAnimation(index);
            }
            else
            {
                Debug.LogWarning("[Left] AnimationController reference is missing!");
            }
        }
        else
        {
            if (textureController != null)
            {
                textureController.SelectMaterial(index);
            }
            else
            {
                Debug.LogWarning("[Right] MaterialController reference is missing!");
            }
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

}
