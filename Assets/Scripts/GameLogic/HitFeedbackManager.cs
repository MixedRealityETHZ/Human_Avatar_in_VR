using System.Collections;
using UnityEngine;
using TMPro;

public class HitFeedbackManager : MonoBehaviour
{
    [Header("Text Display Settings (0=Perfect, 1=Good, 2=Miss)")]
    [SerializeField] private TextMeshProUGUI[] rightHandTexts = new TextMeshProUGUI[3];
    [SerializeField] private TextMeshProUGUI[] leftHandTexts = new TextMeshProUGUI[3];
    [SerializeField] private float textDisplayDuration = 0.5f;

    [Header("Sound References")]
    [SerializeField] private AudioClip sound;
    private AudioSource audioSource;

    [Header("Aura Settings")]
    [SerializeField] private GameObject rightHandAura;
    [SerializeField] private GameObject leftHandAura;
    [SerializeField] private Animator rightHandAuraAnimator;
    [SerializeField] private Animator leftHandAuraAnimator;
    [SerializeField] private float auraDuration = 0.3f;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        HideAllTexts();

        if (rightHandAura != null)
            rightHandAura.SetActive(false);
        if (leftHandAura != null)
            leftHandAura.SetActive(false);
    }

    public void Click(int quality, bool isRightHand)
    {
        //Display text feedback
        DisplayText(quality, isRightHand);

        // Play sound
        PlaySound(quality);

        // Show aura animation (only for Perfect and Good)
        //if (quality != 2) // Don't show aura for miss
        //{
        //    ShowAura(isRightHand);
        //}
    }

    void OnSongComplete()
    {
        //Debug.Log("=== SONG COMPLETE ===");
        //Debug.Log($"Final Score: {currentScore:F2} / 100000");
        //Debug.Log($"Max Combo: {maxCombo}");
        //Debug.Log($"Notes Hit: {notesHit} / {totalNotes}");
        //Debug.Log($"Accuracy: {(currentScore / 1000f):F2}%");
    }

    // =============================== TEXT ======================================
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

        targetText.gameObject.SetActive(true);
        Animator textAnimator = targetText.GetComponent<Animator>();
        if (textAnimator != null)
        {
            // TODO: Trigger animation here
            // Example: textAnimator.SetTrigger("Show");
        }
        StartCoroutine(HideTextAfterDelay(targetText));
    }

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

    IEnumerator HideTextAfterDelay(TextMeshProUGUI text)
    {
        yield return new WaitForSeconds(textDisplayDuration);

        if (text != null)
        {
            text.gameObject.SetActive(false);
        }
    }

    // ================================ AUDIO ==================================
    void PlaySound(int quality)
    {
        if (audioSource == null)
        {
            Debug.LogWarning("AudioSource not available!");
            return;
        }

        if (quality < 2) audioSource.PlayOneShot(sound);

    }

    // ==================== AURA EFFECT ===================
    void ShowAura(bool isRightHand)
    {
        GameObject aura = isRightHand ? rightHandAura : leftHandAura;
        Animator auraAnimator = isRightHand ? rightHandAuraAnimator : leftHandAuraAnimator;

        if (aura == null)
        {
            Debug.LogWarning($"Aura not assigned for {(isRightHand ? "Right" : "Left")} hand");
            return;
        }

        aura.SetActive(true);

        if (auraAnimator != null)
        {
            // TODO: Trigger animation here
            // Example: auraAnimator.SetTrigger("Hit");
        }

        StartCoroutine(HideAuraAfterDelay(aura));
    }

    IEnumerator HideAuraAfterDelay(GameObject aura)
    {
        yield return new WaitForSeconds(auraDuration);

        if (aura != null)
        {
            aura.SetActive(false);
        }
    }

}