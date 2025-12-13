using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class ResultsScreen : MonoBehaviour
{
    [Header("Score Elements")]
    [SerializeField] private GameObject scoreTitleObject;
    [SerializeField] private TextMeshProUGUI scoreValueText;

    [Header("Combo Elements")]
    [SerializeField] private GameObject comboTitleObject;
    [SerializeField] private TextMeshProUGUI comboValueText;

    [Header("New Record")]
    [SerializeField] private GameObject newRecordObject;

    [Header("Continue Button")]
    [SerializeField] private GameObject continueButton;

    [Header("Animation Settings")]
    [SerializeField] private float scoreAnimationDuration = 2f;
    [SerializeField] private float comboAnimationDuration = 1f;
    [SerializeField] private float delayBetweenElements = 0.5f;

    [Header("Testing - Leave unchecked to use real values")]
    [SerializeField] private bool useTestValues = false;
    [SerializeField] private int testScore = 123456;
    [SerializeField] private int testCombo = 999;
    [SerializeField] private bool testShowNewRecord = false;

    private void Start()
    {
        // Disable everything at start
        scoreTitleObject.SetActive(false);
        scoreValueText.gameObject.SetActive(false);
        comboTitleObject.SetActive(false);
        comboValueText.gameObject.SetActive(false);
        newRecordObject.SetActive(false);
        continueButton.SetActive(false);

        // Start the sequence
        StartCoroutine(DisplayResultsSequence());
    }

    private IEnumerator DisplayResultsSequence()
    {
        // Get values (test or real)
        int finalScore = useTestValues ? testScore : GameManager.Instance.GetCurrentScore();
        int finalCombo = useTestValues ? testCombo : GameManager.Instance.GetCurrentMaxCombo();
        bool showNewRecord = useTestValues ? testShowNewRecord : GameManager.Instance.IsTopScore();

        // Wait a moment
        yield return new WaitForSeconds(delayBetweenElements);

        // Show and animate score
        scoreTitleObject.SetActive(true);
        scoreValueText.gameObject.SetActive(true);
        yield return StartCoroutine(AnimateNumber(scoreValueText, 0, finalScore, scoreAnimationDuration, "D6"));

        // Wait before combo
        yield return new WaitForSeconds(delayBetweenElements);

        // Show and animate combo
        comboTitleObject.SetActive(true);
        comboValueText.gameObject.SetActive(true);
        yield return StartCoroutine(AnimateNumber(comboValueText, 0, finalCombo, comboAnimationDuration, "D3"));

        // Wait before showing record/button
        yield return new WaitForSeconds(delayBetweenElements);

        // Show new record if applicable
        if (showNewRecord)
        {
            newRecordObject.SetActive(true);
            yield return new WaitForSeconds(delayBetweenElements);
        }

        // Show continue button
        continueButton.SetActive(true);
    }

    private IEnumerator AnimateNumber(TextMeshProUGUI textComponent, int startValue, int endValue, float duration, string format)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;

            // Smooth ease-out curve
            progress = 1f - Mathf.Pow(1f - progress, 3f);

            int currentValue = Mathf.RoundToInt(Mathf.Lerp(startValue, endValue, progress));
            textComponent.text = currentValue.ToString(format);

            yield return null;
        }

        // Ensure we end on the exact value
        textComponent.text = endValue.ToString(format);
    }
}