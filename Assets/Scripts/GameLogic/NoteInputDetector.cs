using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;
public class NoteInputDetector : MonoBehaviour
{
    [Header("Hit Window Settings")]
    public float hitWindowY = 0f;
    public Transform rightHitWindow;
    public Transform leftHitWindow;

    [Header("Tolerance Settings")]
    [SerializeField] 
    private float perfectTolerance = 0.1f;

    [SerializeField]
    private float goodTolerance = 0.3f;

    [Header("References")]
    public RectTransform notesParentContainer;
    public NoteMovementController movementController;

    [Header("Long Note Audio")]
    public AudioSource rightHandAudio;
    public AudioSource leftHandAudio;

    [Header("Feedback manager")]
    public HitFeedbackManager feedbackManager;
    public GameObject scoreText;
    //public GameObject comboText;

    // Scoring
    private int totalNotes = 0;
    private int notesHit = 0;
    private float currentScore = 0f;
    private int currentCombo = 0;
    private int maxCombo = 0;
    private float scorePerPerfectNote = 0f;

    // Tracking
    private List<NoteData> rightHandNotes = new List<NoteData>();
    private List<NoteData> leftHandNotes = new List<NoteData>();
    private int rightNoteIndex = 0;
    private int leftNoteIndex = 0;

    // Headset
    private bool rightTriggerWasPressed = false;
    private bool leftTriggerWasPressed = false;

    // Text
    private TMP_Text scoreTMP;
    //private TMP_Text comboTMP;
    void Start()
    {

        scoreTMP = scoreText.GetComponent<TMP_Text>();
        //comboTMP = comboText.GetComponent<TMP_Text>();

        if (notesParentContainer == null)
        {
            Debug.LogError("Notes Parent Container not assigned!");
            return;
        }

        if (movementController == null)
        {
            Debug.LogError("Movement Controller not assigned!");
            return;
        }

        // Wait a frame for notes to be spawned, then collect them
        Invoke(nameof(CollectNotes), 0.1f);
    }

    void Update()
    {
        bool rightPressed = false;

        if (Keyboard.current != null && Keyboard.current[Key.H].wasPressedThisFrame)
            rightPressed = true;

        // Right hand VR trigger
        InputDevice rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (rightController.isValid)
        {
            float triggerValue;
            if (rightController.TryGetFeatureValue(CommonUsages.trigger, out triggerValue))
            {
                bool triggerCurrentlyPressed = triggerValue > 0.5f;
                if (triggerCurrentlyPressed && !rightTriggerWasPressed)
                    rightPressed = true;
                rightTriggerWasPressed = triggerCurrentlyPressed;
            }
        }

        if (rightPressed)
            HandleInput(Hand.Right);

        bool leftPressed = false;

        if (Keyboard.current != null && Keyboard.current[Key.F].wasPressedThisFrame)
            leftPressed = true;

        // Left hand VR trigger
        InputDevice leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (leftController.isValid)
        {
            float triggerValue;
            if (leftController.TryGetFeatureValue(CommonUsages.trigger, out triggerValue))
            {
                bool triggerCurrentlyPressed = triggerValue > 0.5f;
                if (triggerCurrentlyPressed && !leftTriggerWasPressed)
                    leftPressed = true;
                leftTriggerWasPressed = triggerCurrentlyPressed;
            }
        }

        if (leftPressed)
            HandleInput(Hand.Left);

        CheckMissed(Hand.Right, rightHandNotes, ref rightNoteIndex, rightHandAudio);
        CheckMissed(Hand.Left, leftHandNotes, ref leftNoteIndex, leftHandAudio);
    }

    void CollectNotes()
    {
        HandleContainer("RightHandNotes", rightHandNotes);
        HandleContainer("LeftHandNotes", leftHandNotes);

        if (totalNotes > 0)
            scorePerPerfectNote = 100000f / totalNotes;

        if (movementController != null)
            movementController.OnSongComplete += OnSongComplete;
    }

    void HandleContainer(string name, List<NoteData> targetList)
    {
        Transform container = notesParentContainer.Find(name);
        if (container == null) return;

        foreach (Transform child in container)
        {
            NoteData note = child.GetComponent<NoteData>();
            if (note == null) continue;

            targetList.Add(note);

            if (note.isLongNote)
            {
                int units = CalculateLongNoteUnits(note);
                note.noteWorth = units;
                totalNotes += units;
            }
            else
            {
                note.noteWorth = 1;
                totalNotes++;
            }
        }
    }

    /// <summary>
    /// Calculate how many note units a long note is worth
    /// </summary>
    int CalculateLongNoteUnits(NoteData noteData)
    {
        Transform endNote = noteData.transform.Find("EndNote");
        if (endNote == null)
            return 1;

        RectTransform endRect = endNote.GetComponent<RectTransform>();
        if (endRect == null)
            return 1;

        float totalLength = Mathf.Abs(endRect.anchoredPosition.y);
        int units = Mathf.Max(1, Mathf.RoundToInt(totalLength / (movementController.distanceUnit * 100f)));

        return units;
    }
    void OnSongComplete()
    {
        Debug.Log("=== SONG COMPLETE ===");
        Debug.Log($"Final Score: {currentScore:F2} / 100000");
        Debug.Log($"Max Combo: {maxCombo}");
        Debug.Log($"Notes Hit: {notesHit} / {totalNotes}");
        Debug.Log($"Accuracy: {(currentScore / 1000f):F2}%");
    }
    
    public int getScore()
    {
        return (int) currentScore;
    }

    public int getCombo()
    {
        return maxCombo;
    }

    /// <summary>
    /// Handle input for a specific hand
    /// </summary>
    void HandleInput(Hand hand)
    {
        List<NoteData> notes = hand == Hand.Right ? rightHandNotes : leftHandNotes;
        int currentIndex = hand == Hand.Right ? rightNoteIndex : leftNoteIndex;

        if (currentIndex >= notes.Count)
            return;

        NoteData currentNote = notes[currentIndex];

        // Skip if note is already disabled
        if (!currentNote.gameObject.activeSelf)
            return;

        if (currentNote.isLongNote)
        {
            if (currentNote.startHit || currentNote.missedStart)
                return;
        }

        // Calculate note position relative to hit window
        float noteWorldY = GetNoteWorldY(currentNote);
        float distanceFromHitWindow = Mathf.Abs(noteWorldY - hitWindowY);

        //HitQuality quality = EvaluateHit(distanceFromHitWindow);
        HitQuality quality =
            distanceFromHitWindow <= perfectTolerance ? HitQuality.Perfect :
            distanceFromHitWindow <= goodTolerance ? HitQuality.Good :
            HitQuality.Miss;

        if (quality == HitQuality.Miss)
            return;

        ProcessHit(currentNote, quality, hand);
    }

    /// <summary>
    /// Process a successful hit
    /// </summary>
    void ProcessHit(NoteData note, HitQuality quality, Hand hand)
    {
        if (note.isLongNote && !note.startHit)
        {
            // Hitting the start of a long note
            if (quality == HitQuality.Miss)
            {
                note.missedStart = true;
                UpdateScore(0, HitQuality.Miss, note.noteWorth);

                if (hand == Hand.Right)
                    rightNoteIndex++;
                else
                    leftNoteIndex++;
            }
            else
            {
                note.startHit = true;
                note.startHitPosition = GetNoteWorldY(note);

                // Calculate and store the distance between start and end note
                Transform endNoteTransform = note.transform.Find("EndNote");
                Transform startNoteTransform = note.transform.Find("StartNote");
                if (endNoteTransform != null && startNoteTransform != null)
                {
                    RectTransform endRect = endNoteTransform.GetComponent<RectTransform>();
                    RectTransform startRect = startNoteTransform.GetComponent<RectTransform>();
                    note.startEndDistance = Mathf.Abs(endRect.anchoredPosition.y - startRect.anchoredPosition.y);
                }

                HideStartNote(note);

                float pointsPerUnit = quality == HitQuality.Perfect ? scorePerPerfectNote : scorePerPerfectNote / 5f;
                float totalPoints = pointsPerUnit * note.noteWorth;
                UpdateScore(totalPoints, quality, note.noteWorth);

                // long note audio
                AudioSource audioToPlay = hand == Hand.Right ? rightHandAudio : leftHandAudio;
                if (audioToPlay != null)
                {
                    audioToPlay.Stop();
                    audioToPlay.Play();
                }
            }
        }
        else if (!note.isLongNote)
        {
            // Regular note
            float points = quality == HitQuality.Perfect ? scorePerPerfectNote : scorePerPerfectNote / 5f;
            UpdateScore(points, quality, note.noteWorth);

            note.gameObject.SetActive(false);

            // Move to next note
            if (hand == Hand.Right)
                rightNoteIndex++;
            else
                leftNoteIndex++;
        }

        int q = quality == HitQuality.Perfect ? 0 : (quality == HitQuality.Good ? 1 : 2);
        bool isRight = hand == Hand.Right;
        feedbackManager.Click(q, isRight, currentCombo, note.isLongNote);
    }

    /// <summary>
    /// Hide just the start note visual, keeping trail and end note visible
    /// </summary>
    void HideStartNote(NoteData note)
    {
        Transform startT = note.transform.Find("StartNote");
        if (startT) startT.gameObject.SetActive(false);

        if (note.TryGetComponent(out UnityEngine.UI.Image img))
            img.enabled = false;

        if (note.TryGetComponent(out SpriteRenderer sr))
            sr.enabled = false;
    }

    /// <summary>
    /// Check for notes that passed the good tolerance (auto-miss) and long note completions
    /// </summary>
    void CheckMissed(Hand hand, List<NoteData> notes, ref int index, AudioSource audio)
    {
        // out of notes
        if (index >= notes.Count) return;

        NoteData note = notes[index];

        // inactive note, skip
        if (!note.gameObject.activeSelf) return;

        // long note finish check
        if (note.isLongNote && note.startHit)
        {
            float y = GetNoteWorldY(note);
            float moved = Mathf.Abs(y - note.startHitPosition);

            if (moved >= note.startEndDistance)
            {
                note.gameObject.SetActive(false);
                index++;


                Debug.Log("audio stopping?");

                if (audio != null)
                {
                    audio.Stop();
                    Debug.Log("audio stopped");
                }
            }

            return;
        }

        // regular miss check
        float worldY = GetNoteWorldY(note);
        float signed = worldY - hitWindowY;

        bool missed =
            movementController.noteDirection > 0
            ? signed < -goodTolerance
            : signed > goodTolerance;

        if (!missed) return;

        UpdateScore(0, HitQuality.Miss, note.noteWorth);
        note.gameObject.SetActive(false);

        feedbackManager.Click(2, hand == Hand.Right, currentCombo, note.isLongNote);

        index++;
    }

    float GetNoteWorldY(NoteData note)
    {
        RectTransform rect = note == null ? null : note.GetComponent<RectTransform>();
        if (rect == null) return 0f;

        float containerOffset = movementController.GetNoteContainerOffset();
        return containerOffset + rect.anchoredPosition.y;
    }

    public int GetTotalNotes() { return totalNotes; }

    /// <summary>
    /// Update score and combo
    /// </summary>
    void UpdateScore(float points, HitQuality quality, int noteWorth = 1)
    {
        currentScore += points;
        notesHit += noteWorth;

        if (quality == HitQuality.Perfect || quality == HitQuality.Good)
        {
            currentCombo++;
            if (currentCombo > maxCombo)
                maxCombo = currentCombo;
        }
        else
        {
            currentCombo = 0;
        }

        scoreTMP.text = Mathf.RoundToInt(currentScore).ToString("D6");
        //comboTMP.text = Mathf.RoundToInt(currentCombo).ToString();
        //comboTMP.text = Mathf.RoundToInt(currentCombo).ToString();

        //// hue goes 0 to 127 based on combo ratio
        //float ratio = totalNotes > 0 ? (float)currentCombo / totalNotes : 0f;
        //float hue = ratio * 127f;

        //// convert hue to Color, Unity wants 0? range
        //Color newColor = Color.HSVToRGB(hue / 127f, 1f, 1f);
        //comboTMP.color = newColor;
    }

    enum Hand
    {
        Left,
        Right
    }

    enum HitQuality
    {
        Perfect,
        Good,
        Miss
    }
}