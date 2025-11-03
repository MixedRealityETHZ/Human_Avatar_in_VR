using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// VR-compatible UI controller for AMASS Motion Player
/// Provides runtime control over animation playback settings
/// </summary>
public class AnimationUIController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The AMASSMotionPlayer component to control")]
    public AMASSMotionPlayer animator;

    [Header("UI Elements - Playback Controls")]
    public Button playPauseButton;
    public Button stopButton;
    public TextMeshProUGUI playPauseButtonText;

    [Header("UI Elements - Mode Selection")]
    public Toggle speedModeToggle;
    public Toggle durationModeToggle;
    public TextMeshProUGUI currentModeText;

    [Header("UI Elements - Speed Multiplier")]
    public Slider speedSlider;
    public TextMeshProUGUI speedValueText;
    public GameObject speedControlsPanel;

    [Header("UI Elements - Total Duration")]
    public Slider durationSlider;
    public TextMeshProUGUI durationValueText;
    public GameObject durationControlsPanel;

    [Header("UI Elements - Info Display")]
    public TextMeshProUGUI infoText;

    [Header("Settings")]
    [Range(0.1f, 5f)]
    public float minSpeed = 0.1f;
    [Range(0.5f, 10f)]
    public float maxSpeed = 3.0f;
    [Range(1f, 60f)]
    public float minDuration = 1.0f;
    [Range(5f, 120f)]
    public float maxDuration = 30.0f;

    private bool isInitialized = false;

    void Start()
    {
        if (animator == null)
        {
            Debug.LogError("AnimationUIController: AMASSMotionPlayer reference is missing!");
            return;
        }

        InitializeUI();
        isInitialized = true;
    }

    void InitializeUI()
    {
        // Setup button callbacks
        if (playPauseButton != null)
            playPauseButton.onClick.AddListener(OnPlayPauseClicked);

        if (stopButton != null)
            stopButton.onClick.AddListener(OnStopClicked);

        // Setup mode toggles
        if (speedModeToggle != null)
        {
            speedModeToggle.onValueChanged.AddListener(OnSpeedModeToggled);
            speedModeToggle.isOn = (animator.playbackMode == AMASSMotionPlayer.PlaybackMode.SpeedMultiplier);
        }

        if (durationModeToggle != null)
        {
            durationModeToggle.onValueChanged.AddListener(OnDurationModeToggled);
            durationModeToggle.isOn = (animator.playbackMode == AMASSMotionPlayer.PlaybackMode.TotalDuration);
        }

        // Setup sliders
        if (speedSlider != null)
        {
            speedSlider.minValue = minSpeed;
            speedSlider.maxValue = maxSpeed;
            speedSlider.value = animator.speedMultiplier;
            speedSlider.onValueChanged.AddListener(OnSpeedChanged);
        }

        if (durationSlider != null)
        {
            durationSlider.minValue = minDuration;
            durationSlider.maxValue = maxDuration;
            durationSlider.value = animator.totalDuration;
            durationSlider.onValueChanged.AddListener(OnDurationChanged);
        }

        // Initial UI state
        UpdateUI();
    }

    void Update()
    {
        if (!isInitialized) return;

        // Update info display every frame
        UpdateInfoDisplay();

        // Update play/pause button text
        UpdatePlayPauseButton();
    }

    void OnPlayPauseClicked()
    {
        if (animator.IsPlaying)
        {
            animator.Pause();
        }
        else
        {
            animator.Play();
        }
    }

    void OnStopClicked()
    {
        animator.Stop();
    }

    void OnSpeedModeToggled(bool isOn)
    {
        if (isOn)
        {
            animator.playbackMode = AMASSMotionPlayer.PlaybackMode.SpeedMultiplier;
            UpdateUI();
        }
    }

    void OnDurationModeToggled(bool isOn)
    {
        if (isOn)
        {
            animator.playbackMode = AMASSMotionPlayer.PlaybackMode.TotalDuration;
            UpdateUI();
        }
    }

    void OnSpeedChanged(float value)
    {
        animator.speedMultiplier = value;
        UpdateSpeedValueText();
    }

    void OnDurationChanged(float value)
    {
        animator.totalDuration = value;
        UpdateDurationValueText();
    }

    void UpdateUI()
    {
        // Show/hide panels based on mode
        bool isSpeedMode = animator.playbackMode == AMASSMotionPlayer.PlaybackMode.SpeedMultiplier;

        if (speedControlsPanel != null)
            speedControlsPanel.SetActive(isSpeedMode);

        if (durationControlsPanel != null)
            durationControlsPanel.SetActive(!isSpeedMode);

        // Update text displays
        if (currentModeText != null)
        {
            currentModeText.text = isSpeedMode ? "Mode: Speed Multiplier" : "Mode: Total Duration";
        }

        UpdateSpeedValueText();
        UpdateDurationValueText();
    }

    void UpdatePlayPauseButton()
    {
        if (playPauseButtonText != null)
        {
            playPauseButtonText.text = animator.IsPlaying ? "Pause" : "Play";
        }
    }

    void UpdateSpeedValueText()
    {
        if (speedValueText != null)
        {
            speedValueText.text = $"{animator.speedMultiplier:F2}x";
        }
    }

    void UpdateDurationValueText()
    {
        if (durationValueText != null)
        {
            durationValueText.text = $"{animator.totalDuration:F2}s";
        }
    }

    void UpdateInfoDisplay()
    {
        if (infoText == null) return;

        float originalDuration = animator.GetOriginalDuration();
        float currentDuration = animator.GetCurrentDuration();
        float effectiveSpeed = animator.playbackMode == AMASSMotionPlayer.PlaybackMode.SpeedMultiplier
            ? animator.speedMultiplier
            : (originalDuration / animator.totalDuration);

        string info = $"Original: {originalDuration:F2}s\n";
        info += $"Current: {currentDuration:F2}s\n";
        info += $"Speed: {effectiveSpeed:F2}x\n";
        info += $"Interpolation: {(animator.useInterpolation ? "ON" : "OFF")}";

        infoText.text = info;
    }

    // Public methods to be called from UI buttons
    public void TogglePlayPause()
    {
        OnPlayPauseClicked();
    }

    public void StopAnimation()
    {
        OnStopClicked();
    }

    public void ResetAnimation()
    {
        animator.SetFrame(0);
    }

    public void ToggleInterpolation()
    {
        animator.useInterpolation = !animator.useInterpolation;
    }
}
