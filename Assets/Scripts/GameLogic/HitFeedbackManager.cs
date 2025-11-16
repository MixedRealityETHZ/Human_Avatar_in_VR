using System.Collections;
using UnityEngine;
using TMPro;

public class HitFeedbackManager : MonoBehaviour
{
    [Header("Text Feedback References")]
    [Tooltip("TextMeshPro elements for right hand track (0=Perfect, 1=Good, 2=Miss)")]
    public TextMeshProUGUI[] rightHandTexts = new TextMeshProUGUI[3];

    [Tooltip("TextMeshPro elements for left hand track (0=Perfect, 1=Good, 2=Miss)")]
    public TextMeshProUGUI[] leftHandTexts = new TextMeshProUGUI[3];

    [Header("Text Display Settings")]
    [Tooltip("How long the text stays visible (in seconds)")]
    public float textDisplayDuration = 0.5f;

    [Header("Sound References")]
    [Tooltip("Sound to play on Perfect hit")]
    public AudioClip perfectSound;

    [Tooltip("Sound to play on Good hit")]
    public AudioClip goodSound;

    [Tooltip("Sound to play on Miss")]
    public AudioClip missSound;

    [Header("Aura Animation References")]
    [Tooltip("Sprite/GameObject for right hand aura")]
    public GameObject rightHandAura;

    [Tooltip("Sprite/GameObject for left hand aura")]
    public GameObject leftHandAura;

    [Tooltip("Animator for right hand aura")]
    public Animator rightHandAuraAnimator;

    [Tooltip("Animator for left hand aura")]
    public Animator leftHandAuraAnimator;

    [Header("Aura Settings")]
    [Tooltip("How long the aura animation plays (in seconds)")]
    public float auraDuration = 0.3f;

    // Audio source for playing sounds
    private AudioSource audioSource;

    void Awake()
    {
        // Get or add AudioSource component
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        //// Initialize all texts as hidden
        //HideAllTexts();

        //// Initialize auras as hidden
        //if (rightHandAura != null)
        //    rightHandAura.SetActive(false);
        //if (leftHandAura != null)
        //    leftHandAura.SetActive(false);
    }

    /// <summary>
    /// Main function to call when a note is hit
    /// </summary>
    /// <param name="quality">0 = Perfect, 1 = Good, 2 = Miss</param>
    /// <param name="isRightHand">True for right hand, false for left hand</param>
    public void Click(int quality, bool isRightHand)
    {
        // Display text feedback
        //DisplayText(quality, isRightHand);

        // Play sound
        PlaySound(quality);

        // Show aura animation (only for Perfect and Good)
        //if (quality != 2) // Don't show aura for miss
        //{
        //    ShowAura(isRightHand);
        //}
    }

    /// <summary>
    /// Display the appropriate text for the hit quality
    /// </summary>
    void DisplayText(int quality, bool isRightHand)
    {
        TextMeshProUGUI[] texts = isRightHand ? rightHandTexts : leftHandTexts;

        if (texts == null || quality < 0 || quality >= texts.Length)
        {
            Debug.LogWarning($"Invalid text reference or quality index: {quality}");
            return;
        }

        TextMeshProUGUI targetText = texts[quality];

        if (targetText == null)
        {
            Debug.LogWarning($"Text element not assigned for quality {quality}, hand: {(isRightHand ? "Right" : "Left")}");
            return;
        }

        // Show the text
        targetText.gameObject.SetActive(true);

        // Trigger animation (placeholder - setup animator later)
        Animator textAnimator = targetText.GetComponent<Animator>();
        if (textAnimator != null)
        {
            // TODO: Trigger animation here
            // Example: textAnimator.SetTrigger("Show");
        }

        // Start coroutine to hide text after duration
        StartCoroutine(HideTextAfterDelay(targetText));
    }

    /// <summary>
    /// Hide text after the specified duration
    /// </summary>
    IEnumerator HideTextAfterDelay(TextMeshProUGUI text)
    {
        yield return new WaitForSeconds(textDisplayDuration);

        if (text != null)
        {
            text.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Play sound based on hit quality
    /// </summary>
    void PlaySound(int quality)
    {
        if (audioSource == null)
        {
            Debug.LogWarning("AudioSource not available!");
            return;
        }

        AudioClip clipToPlay = null;

        switch (quality)
        {
            case 0: // Perfect
                clipToPlay = perfectSound;
                break;
            case 1: // Good
                clipToPlay = goodSound;
                break;
            case 2: // Miss
                clipToPlay = missSound;
                break;
        }

        if (clipToPlay != null)
        {
            audioSource.PlayOneShot(clipToPlay);
        }
        else
        {
            Debug.LogWarning($"Sound clip not assigned for quality: {quality}");
        }
    }

    /// <summary>
    /// Show aura animation for the specified hand
    /// </summary>
    void ShowAura(bool isRightHand)
    {
        GameObject aura = isRightHand ? rightHandAura : leftHandAura;
        Animator auraAnimator = isRightHand ? rightHandAuraAnimator : leftHandAuraAnimator;

        if (aura == null)
        {
            Debug.LogWarning($"Aura not assigned for {(isRightHand ? "Right" : "Left")} hand");
            return;
        }

        // Show the aura
        aura.SetActive(true);

        // Trigger animation if animator is assigned
        if (auraAnimator != null)
        {
            // TODO: Trigger animation here
            // Example: auraAnimator.SetTrigger("Hit");
        }

        // Start coroutine to hide aura after duration
        StartCoroutine(HideAuraAfterDelay(aura));
    }

    /// <summary>
    /// Hide aura after the specified duration
    /// </summary>
    IEnumerator HideAuraAfterDelay(GameObject aura)
    {
        yield return new WaitForSeconds(auraDuration);

        if (aura != null)
        {
            aura.SetActive(false);
        }
    }

    /// <summary>
    /// Hide all text elements (used at initialization)
    /// </summary>
    void HideAllTexts()
    {
        foreach (var text in rightHandTexts)
        {
            if (text != null)
                text.gameObject.SetActive(false);
        }

        foreach (var text in leftHandTexts)
        {
            if (text != null)
                text.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Public function to manually play sound (optional)
    /// </summary>
    public void PlayHitSound(int quality)
    {
        PlaySound(quality);
    }

    /// <summary>
    /// Public function to manually show aura (optional)
    /// </summary>
    public void TriggerAura(bool isRightHand)
    {
        ShowAura(isRightHand);
    }

    /// <summary>
    /// Public function to manually show text (optional)
    /// </summary>
    public void ShowHitText(int quality, bool isRightHand)
    {
        DisplayText(quality, isRightHand);
    }
}