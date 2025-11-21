using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class NoteInputDetector : MonoBehaviour
{
    [Header("Hit Window Settings")]
    [Tooltip("Y position of the hit window center")]
    public float hitWindowY = 0f;

    [Tooltip("Transform of the right hand hit window (for visual reference)")]
    public Transform rightHitWindow;

    [Tooltip("Transform of the left hand hit window (for visual reference)")]
    public Transform leftHitWindow;

    [Header("Tolerance Settings")]
    [SerializeField]
    [Tooltip("Perfect hit tolerance (distance from center in units)")]
    private float perfectTolerance = 0.1f;

    [SerializeField]
    [Tooltip("Good hit tolerance (distance from center in units)")]
    private float goodTolerance = 0.3f;

    [Header("References")]
    [Tooltip("Parent container holding all notes")]
    public RectTransform notesParentContainer;

    [Tooltip("Movement controller to get container offset")]
    public NoteMovementController movementController;

    [Header("Long Note Audio")]
    [Tooltip("Audio source for right hand long notes")]
    public AudioSource rightHandAudio;

    [Tooltip("Audio source for left hand long notes")]
    public AudioSource leftHandAudio;

    [Tooltip("Feedback manager")]
    public HitFeedbackManager feedbackManager;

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

    void Start()
    {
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

        if (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame)
            rightPressed = true;

        if (rightPressed)
            HandleInput(Hand.Right);

        bool leftPressed = false;

        if (Keyboard.current != null && Keyboard.current[Key.F].wasPressedThisFrame)
            leftPressed = true;

        if (Gamepad.current != null && Gamepad.current.leftTrigger.wasPressedThisFrame)
            leftPressed = true;

        if (leftPressed)
            HandleInput(Hand.Left);
            //HandleInput(leftHandNotes, ref leftNoteIndex, Hand.Left);

        CheckMissed(Hand.Right, rightHandNotes, ref rightNoteIndex, rightHandAudio);
        CheckMissed(Hand.Left, leftHandNotes, ref leftNoteIndex, leftHandAudio);

        //CheckForMissedNotes();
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

        // For long notes, check if we're hitting the start or it's already been hit
        if (currentNote.isLongNote)
        {
            // If start already hit, ignore further input until end note arrives
            if (currentNote.startHit)
            {
                Debug.Log($"{hand} hand: Ignoring input - waiting for long note end");
                return;
            }

            // If start was missed, ignore further input
            if (currentNote.missedStart)
                return;
        }

        // Calculate note position relative to hit window
        float noteWorldY = GetNoteWorldY(currentNote);
        float distanceFromHitWindow = Mathf.Abs(noteWorldY - hitWindowY);

        // Evaluate hit quality
        //HitQuality quality = EvaluateHit(distanceFromHitWindow);
        HitQuality quality =
            distanceFromHitWindow <= perfectTolerance ? HitQuality.Perfect :
            distanceFromHitWindow <= goodTolerance ? HitQuality.Good :
            HitQuality.Miss;

        if (quality == HitQuality.Miss)
        {
            // Too early
            Debug.Log($"{hand} hand: Too early! Distance: {distanceFromHitWindow:F3}");
            return;
        }

        // Process hit
        ProcessHit(currentNote, quality, hand);
    }

    /// <summary>
    /// Process a successful hit
    /// </summary>
    void ProcessHit(NoteData note, HitQuality quality, Hand hand)
    {
        int q = quality == HitQuality.Perfect ? 0 : (quality == HitQuality.Good ? 1 : 2);
        bool isRight = hand == Hand.Right;
        feedbackManager.Click(q, isRight);
        if (note.isLongNote && !note.startHit)
        {
            // Hitting the start of a long note
            if (quality == HitQuality.Miss)
            {
                note.missedStart = true;
                UpdateScore(0, HitQuality.Miss, note.noteWorth);

                // Move to next note
                if (hand == Hand.Right)
                    rightNoteIndex++;
                else
                    leftNoteIndex++;

                Debug.Log($"{hand} hand: MISS (Long note start) - Score: {currentScore:F2}, Combo: {currentCombo}");
            }
            else
            {
                // Mark start as hit and hide the start note
                note.startHit = true;

                // Record the current Y position of the whole note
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

                // Hide only the start note visual (not the entire GameObject)
                HideStartNote(note);

                // Award points for the long note
                float pointsPerUnit = quality == HitQuality.Perfect ? scorePerPerfectNote : scorePerPerfectNote / 5f;
                float totalPoints = pointsPerUnit * note.noteWorth;
                UpdateScore(totalPoints, quality, note.noteWorth);

                // Play long note audio
                AudioSource audioToPlay = hand == Hand.Right ? rightHandAudio : leftHandAudio;
                if (audioToPlay != null)
                {
                    audioToPlay.Stop(); // Stop any currently playing audio
                    audioToPlay.Play(); // Start from beginning
                }

                Debug.Log($"{hand} hand: {quality} (Long note start, worth {note.noteWorth} notes) - Score: {currentScore:F2}, Combo: {currentCombo}");

                // DON'T advance index yet - wait for end note to reach hit window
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

            Debug.Log($"{hand} hand: {quality} - Score: {currentScore:F2}, Combo: {currentCombo}");
        }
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

        // one boolean, no branches
        bool missed =
            movementController.noteDirection > 0
            ? signed < -goodTolerance
            : signed > goodTolerance;

        if (!missed) return;

        UpdateScore(0, HitQuality.Miss, note.noteWorth);
        note.gameObject.SetActive(false);

        feedbackManager.Click(2, hand == Hand.Right);

        index++;
    }




    //void CheckForMissedNotes()
    //{
    //    CheckMissedNotesForHand(Hand.Right);
    //    CheckMissedNotesForHand(Hand.Left);
    //}

    //void CheckMissedNotesForHand(Hand hand)
    //{
    //    List<NoteData> notes = hand == Hand.Right ? rightHandNotes : leftHandNotes;
    //    int currentIndex = hand == Hand.Right ? rightNoteIndex : leftNoteIndex;

    //    if (currentIndex >= notes.Count)
    //        return;

    //    NoteData currentNote = notes[currentIndex];

    //    if (!currentNote.gameObject.activeSelf)
    //        return;

    //    // If it's a long note with start hit, check if end note reached hit window
    //    if (currentNote.isLongNote && currentNote.startHit)
    //    {
    //        // Debug.Log($"[{hand}] Long note check started for {currentNote.name}");

    //        float currentWholeY = GetNoteWorldY(currentNote);
    //        float distanceMoved = Mathf.Abs(currentWholeY - currentNote.startHitPosition);

    //        // Debug.Log($"[{hand}] startHitPosition: {currentNote.startHitPosition}, currentWholeY: {currentWholeY}, distanceMoved: {distanceMoved}, startEndDistance: {currentNote.startEndDistance}");

    //        if (distanceMoved >= currentNote.startEndDistance)
    //        {
    //            // Debug.Log($"[{hand}] Long note COMPLETE for {currentNote.name}");

    //            currentNote.gameObject.SetActive(false);

    //            if (hand == Hand.Right)
    //                rightNoteIndex++;
    //            else
    //                leftNoteIndex++;

    //            AudioSource audioToPlay = hand == Hand.Right ? rightHandAudio : leftHandAudio;
    //            if (audioToPlay != null)
    //            {
    //                audioToPlay.Stop();
    //            }
    //            //Debug.Log($"{hand} hand: Long note completed, advancing to next");
    //            return;
    //        }

    //        return;
    //    }


    //    // Check for regular misses (start note or regular notes)
    //    float noteWorldY = GetNoteWorldY(currentNote);
    //    float distanceSigned = noteWorldY - hitWindowY;

    //    bool missedNote = false;

    //    if (movementController.noteDirection > 0)
    //    {
    //        // Notes moving downward
    //        missedNote = distanceSigned < -goodTolerance;
    //    }
    //    else
    //    {
    //        // Notes moving upward
    //        missedNote = distanceSigned > goodTolerance;
    //    }

    //    if (missedNote)
    //    {
    //        UpdateScore(0, HitQuality.Miss, currentNote.noteWorth);
    //        currentNote.gameObject.SetActive(false);

    //        //Debug.Log($"{hand} hand: AUTO-MISS (passed window) - Score: {currentScore:F2}, Combo: {currentCombo}");

    //        feedbackManager.Click(2, hand == Hand.Right); // 2 = miss

    //        if (hand == Hand.Right)
    //            rightNoteIndex++;
    //        else
    //            leftNoteIndex++;
    //    }
    //}



    float GetNoteWorldY(NoteData note)
    {
        RectTransform rect = note == null ? null : note.GetComponent<RectTransform>();
        if (rect == null) return 0f;

        float containerOffset = movementController.GetNoteContainerOffset();
        return containerOffset + rect.anchoredPosition.y;
    }

    /// <summary>
    /// Update score and combo
    /// </summary>
    void UpdateScore(float points, HitQuality quality, int noteWorth = 1)
    {
        currentScore += points;
        notesHit += noteWorth;

        // Combo increases for both Perfect and Good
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