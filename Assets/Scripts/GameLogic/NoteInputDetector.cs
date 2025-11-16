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
        // Check for right hand input
        bool rightPressed = false;

        // Keyboard input
        if (Keyboard.current != null && Keyboard.current[Key.H].wasPressedThisFrame)
        {
            rightPressed = true;
        }

        // VR trigger
        if (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame)
        {
            rightPressed = true;
        }

        if (rightPressed)
            HandleInput(Hand.Right);

        bool leftPressed = false;

        // Keyboard input
        if (Keyboard.current != null && Keyboard.current[Key.F].wasPressedThisFrame)
        {
            leftPressed = true;
        }

        // VR trigger
        if (Gamepad.current != null && Gamepad.current.leftTrigger.wasPressedThisFrame)
        {
            leftPressed = true;
        }

        if (leftPressed)
            HandleInput(Hand.Left);

        // Check for missed notes and long note completions
        CheckForMissedNotes();
    }

    /// <summary>
    /// Collect all notes from the containers
    /// </summary>
    void CollectNotes()
    {
        Transform rightContainer = notesParentContainer.Find("RightHandNotes");
        Transform leftContainer = notesParentContainer.Find("LeftHandNotes");

        if (rightContainer != null)
        {
            foreach (Transform child in rightContainer)
            {
                NoteData noteData = child.GetComponent<NoteData>();
                if (noteData != null)
                {
                    rightHandNotes.Add(noteData);

                    // Count long notes as multiple notes based on their duration
                    if (noteData.isLongNote)
                    {
                        int noteUnits = CalculateLongNoteUnits(noteData);
                        totalNotes += noteUnits;
                        noteData.noteWorth = noteUnits;
                    }
                    else
                    {
                        totalNotes++;
                        noteData.noteWorth = 1;
                    }
                }
            }
        }

        if (leftContainer != null)
        {
            foreach (Transform child in leftContainer)
            {
                NoteData noteData = child.GetComponent<NoteData>();
                if (noteData != null)
                {
                    leftHandNotes.Add(noteData);

                    // Count long notes as multiple notes based on their duration
                    if (noteData.isLongNote)
                    {
                        int noteUnits = CalculateLongNoteUnits(noteData);
                        totalNotes += noteUnits;
                        noteData.noteWorth = noteUnits;
                    }
                    else
                    {
                        totalNotes++;
                        noteData.noteWorth = 1;
                    }
                }
            }
        }

        if (totalNotes > 0)
        {
            scorePerPerfectNote = 100000f / totalNotes;
        }

        Debug.Log($"Collected notes - Right: {rightHandNotes.Count}, Left: {leftHandNotes.Count}, Total: {totalNotes}");
        Debug.Log($"Score per perfect note: {scorePerPerfectNote:F2}");

        // Subscribe to song complete event
        if (movementController != null)
        {
            movementController.OnSongComplete += OnSongComplete;
        }
    }

    /// <summary>
    /// Calculate how many note units a long note is worth
    /// </summary>
    int CalculateLongNoteUnits(NoteData noteData)
    {
        // Get the end note to calculate total length
        Transform endNote = noteData.transform.Find("EndNote");
        if (endNote == null)
            return 1;

        RectTransform endRect = endNote.GetComponent<RectTransform>();
        if (endRect == null)
            return 1;

        // Calculate length in units based on the distance between start and end
        float totalLength = Mathf.Abs(endRect.anchoredPosition.y);

        // Divide by distance unit to get number of units (round to nearest)
        int units = Mathf.Max(1, Mathf.RoundToInt(totalLength / (movementController.distanceUnit * 100f)));

        return units;
    }

    /// <summary>
    /// Called when the song is complete
    /// </summary>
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
        HitQuality quality = EvaluateHit(distanceFromHitWindow);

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
        Debug.Log($"[HideStartNote] Hiding visuals for note {note.name}");

        Transform startVisual = note.transform.Find("StartNote");
        if (startVisual != null)
        {
            Debug.Log("[HideStartNote] Found StartNote child, disabling it");
            startVisual.gameObject.SetActive(false);
        }

        var image = note.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
        {
            Debug.Log("[HideStartNote] Found Image component, disabling it");
            image.enabled = false;
        }

        var spriteRenderer = note.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            Debug.Log("[HideStartNote] Found SpriteRenderer, disabling it");
            spriteRenderer.enabled = false;
        }
    }


    /// <summary>
    /// Check for notes that passed the good tolerance (auto-miss) and long note completions
    /// </summary>
    void CheckForMissedNotes()
    {
        CheckMissedNotesForHand(Hand.Right);
        CheckMissedNotesForHand(Hand.Left);
    }

    void CheckMissedNotesForHand(Hand hand)
    {
        List<NoteData> notes = hand == Hand.Right ? rightHandNotes : leftHandNotes;
        int currentIndex = hand == Hand.Right ? rightNoteIndex : leftNoteIndex;

        if (currentIndex >= notes.Count)
            return;

        NoteData currentNote = notes[currentIndex];

        if (!currentNote.gameObject.activeSelf)
            return;

        // If it's a long note with start hit, check if end note reached hit window
        if (currentNote.isLongNote && currentNote.startHit)
        {
            Debug.Log($"[{hand}] Long note check started for {currentNote.name}");

            // Get current Y position of the whole note
            float currentWholeY = GetNoteWorldY(currentNote);

            // Calculate how much the note has moved since start was hit
            float distanceMoved = Mathf.Abs(currentWholeY - currentNote.startHitPosition);

            Debug.Log($"[{hand}] startHitPosition: {currentNote.startHitPosition}, currentWholeY: {currentWholeY}, distanceMoved: {distanceMoved}, startEndDistance: {currentNote.startEndDistance}");

            // Disable the note if it has moved by the distance between start and end
            if (distanceMoved >= currentNote.startEndDistance)
            {
                Debug.Log($"[{hand}] Long note COMPLETE for {currentNote.name}");

                currentNote.gameObject.SetActive(false);

                if (hand == Hand.Right)
                    rightNoteIndex++;
                else
                    leftNoteIndex++;

                AudioSource audioToPlay = hand == Hand.Right ? rightHandAudio : leftHandAudio;
                if (audioToPlay != null)
                {
                    audioToPlay.Stop(); // Stop any currently playing audio
                }
                Debug.Log($"{hand} hand: Long note completed, advancing to next");
                return;
            }

            return;
        }


        // Check for regular misses (start note or regular notes)
        float noteWorldY = GetNoteWorldY(currentNote);
        float distanceSigned = noteWorldY - hitWindowY;

        bool missedNote = false;

        if (movementController.noteDirection > 0)
        {
            // Notes moving downward
            missedNote = distanceSigned < -goodTolerance;
        }
        else
        {
            // Notes moving upward
            missedNote = distanceSigned > goodTolerance;
        }

        if (missedNote)
        {
            UpdateScore(0, HitQuality.Miss, currentNote.noteWorth);
            currentNote.gameObject.SetActive(false);

            Debug.Log($"{hand} hand: AUTO-MISS (passed window) - Score: {currentScore:F2}, Combo: {currentCombo}");

            if (hand == Hand.Right)
                rightNoteIndex++;
            else
                leftNoteIndex++;
        }
    }

    /// <summary>
    /// Get the world Y position of a note
    /// </summary>
    float GetNoteWorldY(NoteData note)
    {
        return GetNoteWorldY(note.GetComponent<RectTransform>());
    }

    float GetNoteWorldY(RectTransform rectTransform)
    {
        if (rectTransform == null)
            return 0f;

        // Get container offset
        float containerOffset = movementController.GetNoteContainerOffset();

        // Get note's local position relative to container
        float noteLocalY = rectTransform.anchoredPosition.y;

        // Calculate world Y (container offset + note local position + parent offsets)
        float noteWorldY = containerOffset + noteLocalY;

        return noteWorldY;
    }

    /// <summary>
    /// Evaluate hit quality based on distance from hit window
    /// </summary>
    HitQuality EvaluateHit(float distance)
    {
        if (distance <= perfectTolerance)
            return HitQuality.Perfect;
        else if (distance <= goodTolerance)
            return HitQuality.Good;
        else
            return HitQuality.Miss;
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

    /// <summary>
    /// Get final score (can be called at end of song)
    /// </summary>
    public float GetFinalScore()
    {
        return currentScore;
    }

    public int GetMaxCombo()
    {
        return maxCombo;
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

// Extension to NoteData class
public partial class NoteData
{
    public bool startHit = false;      // For long notes: whether start was hit
    public bool missedStart = false;   // For long notes: whether start was missed
    public int noteWorth = 1;          // How many notes this is worth (for long notes)
    public float startHitPosition = 0f; // Y position of whole note when start was hit
    public float startEndDistance = 0f; // Distance between start and end note
}