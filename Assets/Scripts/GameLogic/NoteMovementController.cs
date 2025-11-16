using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class NoteMovementController : MonoBehaviour
{
    [Header("Note References")]
    [Tooltip("Parent container that holds all notes - this will be moved")]
    public RectTransform notesParentContainer;

    [Header("Movement Settings")]
    [Tooltip("BPM of the song (beats per minute)")]
    public float bpm = 120f;

    [Tooltip("Distance unit - should match the spawner's distanceUnit")]
    public float distanceUnit = 1f;

    [Tooltip("Direction: 1 = downward (notes fall), -1 = upward (notes rise)")]
    public int noteDirection = 1;

    [Tooltip("Number of beats to wait before first note reaches hit window (for sync adjustment)")]
    public float beatsBeforeStart = 0f;

    [Header("Audio Tracks")]
    [Tooltip("Starting audio (countdown, intro, etc.) - plays first")]
    public AudioClip startingAudio;

    [Tooltip("Main song audio - plays after starting audio")]
    public AudioClip mainSongAudio;

    [Tooltip("Ending audio (applause, finish sound, etc.) - plays after main song")]
    public AudioClip endingAudio;

    [Header("Timing Settings")]
    [Tooltip("Delay before starting the first audio (in seconds)")]
    public float startDelay = 0f;

    [Header("Audio Source")]
    [Tooltip("AudioSource component for playing tracks")]
    public AudioSource audioSource;

    // Internal state
    private bool isPlaying = false;
    private float gameTime = 0f;
    private float movementSpeed;
    private GamePhase currentPhase = GamePhase.Waiting;

    // Public properties
    public float CurrentGameTime => gameTime;
    public bool IsPlaying => isPlaying;
    public GamePhase CurrentPhase => currentPhase;

    // Events
    public System.Action OnStartingAudioBegin;
    public System.Action OnMainSongBegin;
    public System.Action OnSongComplete;

    public enum GamePhase
    {
        Waiting,
        StartingAudio,
        MainSong,
        EndingAudio,
        Finished
    }

    void Start()
    {
        // Validate references
        if (notesParentContainer == null)
        {
            //Debug.LogError("Notes Parent Container not assigned!");
            return;
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Calculate movement speed based on BPM and units
        CalculateMovementSpeed();

        // Start initialization with delay
        StartCoroutine(Initialize());
    }

    /// <summary>
    /// Initialization coroutine with customizable delay
    /// </summary>
    IEnumerator Initialize()
    {
        //Debug.Log($"Parent container '{notesParentContainer.name}' ready for movement");

        // Wait before starting the audio sequence
        if (startDelay > 0)
        {
            //Debug.Log($"Waiting {startDelay} seconds before starting audio...");
            yield return new WaitForSeconds(startDelay);
        }

        // Start the game sequence
        StartCoroutine(GameSequence());
    }

    void Update()
    {
        if (isPlaying)
        {
            // Update game time
            gameTime += Time.deltaTime;

            // Move notes
            MoveNotes();

            // Debug movement (can be disabled in production)
            if (Time.frameCount % 60 == 0) // Log every 60 frames (~1 second)
            {
                //Debug.Log($"[Movement] IsPlaying: {isPlaying}, Speed: {movementSpeed:F2} units/sec, " +
                         //$"GameTime: {gameTime:F2}s, Container Y: {GetNoteContainerOffset():F2}");
            }
        }
    }

    /// <summary>
    /// Calculates movement speed based on BPM and distance units
    /// BPM = beats per minute
    /// Each beat should advance one distanceUnit through the hit window
    /// noteDirection: 1 = notes spawn above and move down, -1 = notes spawn below and move up
    /// </summary>
    void CalculateMovementSpeed()
    {
        // BPM means beats per minute
        // We want each beat (1 distanceUnit) to reach the hit window in (60/BPM) seconds
        // Speed = distanceUnit / (60/BPM) = (BPM/60) * distanceUnit units per second

        float unitsPerSecond = (bpm / 60f) * distanceUnit;

        // Apply direction:
        // noteDirection = 1: notes spawn above (positive Y), move down (negative speed)
        // noteDirection = -1: notes spawn below (negative Y), move up (positive speed)
        movementSpeed = -unitsPerSecond * noteDirection;

        //Debug.Log($"[Movement] Speed calculated: {movementSpeed:F2} units/second");
        //Debug.Log($"[Movement] BPM: {bpm}, Distance Unit: {distanceUnit}, Direction: {noteDirection}");
        //Debug.Log($"[Movement] At {bpm} BPM, one beat takes {60f / bpm:F3} seconds");
        //Debug.Log($"[Movement] In 60 seconds, {Mathf.Abs(movementSpeed * 60f / distanceUnit):F2} beats will pass through hit window");
    }

    /// <summary>
    /// Moves all notes in the specified direction
    /// Moves the parent container that holds all notes
    /// </summary>
    void MoveNotes()
    {
        if (notesParentContainer == null)
        {
            //Debug.LogWarning("[Movement] Parent container is null!");
            return;
        }

        // Calculate movement this frame
        // movementSpeed is already negative, so this moves notes DOWN toward hit window
        float movementThisFrame = movementSpeed * Time.deltaTime;

        // Move the parent container's Y position
        Vector2 pos = notesParentContainer.anchoredPosition;
        pos.y += movementThisFrame;
        notesParentContainer.anchoredPosition = pos;
    }

    /// <summary>
    /// Main game sequence coroutine - handles all audio phases automatically
    /// </summary>
    IEnumerator GameSequence()
    {
        // Phase 1: Starting Audio (if provided)
        if (startingAudio != null)
        {
            currentPhase = GamePhase.StartingAudio;
            //Debug.Log("Starting Phase: Starting Audio");

            audioSource.clip = startingAudio;
            audioSource.Play();
            OnStartingAudioBegin?.Invoke();

            // Wait for starting audio to finish
            yield return new WaitForSeconds(startingAudio.length);
        }

        // Phase 2: Main Song
        if (mainSongAudio != null)
        {
            currentPhase = GamePhase.MainSong;
            //Debug.Log("Starting Phase: Main Song");

            audioSource.clip = mainSongAudio;
            audioSource.Play();
            OnMainSongBegin?.Invoke();

            // Wait for the specified number of beats before starting note movement
            if (beatsBeforeStart > 0)
            {
                float waitTime = (beatsBeforeStart / bpm) * 60f; // Convert beats to seconds
                //Debug.Log($"Waiting {beatsBeforeStart} beats ({waitTime:F3} seconds) before starting note movement");
                yield return new WaitForSeconds(waitTime);
            }

            // Start moving notes
            isPlaying = true;
            gameTime = 0f;

            // Wait for main song to finish (minus the beats we already waited)
            float remainingTime = mainSongAudio.length - (beatsBeforeStart > 0 ? (beatsBeforeStart / bpm) * 60f : 0f);
            yield return new WaitForSeconds(remainingTime);

            // Stop moving notes
            isPlaying = false;
        }
        else
        {
            //Debug.LogWarning("Main song audio not assigned! Starting movement anyway.");
            currentPhase = GamePhase.MainSong;
            isPlaying = true;
            OnMainSongBegin?.Invoke();
        }

        // Phase 3: Ending Audio (if provided)
        if (endingAudio != null)
        {
            currentPhase = GamePhase.EndingAudio;
            //Debug.Log("Starting Phase: Ending Audio");

            audioSource.clip = endingAudio;
            audioSource.Play();

            // Wait for ending audio to finish
            yield return new WaitForSeconds(endingAudio.length);
        }

        // Phase 4: Finished
        currentPhase = GamePhase.Finished;
        //Debug.Log("Song Complete!");

        OnSongComplete?.Invoke();
        FinishScene();
    }

    /// <summary>
    /// Called when the song sequence is complete
    /// Can be extended to handle scene transitions, scoring screens, etc.
    /// </summary>
    void FinishScene()
    {
        //Debug.Log("FinishScene called - Song has ended");
    }

    /// <summary>
    /// Example method for loading next scene after delay
    /// </summary>
    IEnumerator LoadNextSceneAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        // UnityEngine.SceneManagement.SceneManager.LoadScene("MenuScene");
    }

    /// <summary>
    /// Public method to pause the game
    /// </summary>
    public void Pause()
    {
        if (isPlaying)
        {
            isPlaying = false;
            audioSource.Pause();
            //Debug.Log("Game paused");
        }
    }

    /// <summary>
    /// Public method to resume the game
    /// </summary>
    public void Resume()
    {
        if (!isPlaying && currentPhase != GamePhase.Finished)
        {
            isPlaying = true;
            audioSource.UnPause();
            //Debug.Log("Game resumed");
        }
    }

    /// <summary>
    /// Public method to restart the sequence
    /// </summary>
    public void Restart()
    {
        StopAllCoroutines();
        isPlaying = false;
        gameTime = 0f;
        audioSource.Stop();

        // Reset parent container position
        if (notesParentContainer != null)
        {
            notesParentContainer.anchoredPosition = Vector2.zero;
        }

        StartCoroutine(GameSequence());
        //Debug.Log("Game restarted");
    }

    /// <summary>
    /// Get the current position offset of notes (useful for hit detection)
    /// </summary>
    public float GetNoteContainerOffset()
    {
        if (notesParentContainer != null)
        {
            return notesParentContainer.anchoredPosition.y;
        }
        return 0f;
    }
}