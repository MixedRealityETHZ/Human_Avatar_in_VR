using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class NoteMovementController : MonoBehaviour
{
    [Header("Note References")]
    [SerializeField] private RectTransform notesParentContainer;

    [Header("Movement Settings")]
    [SerializeField] private float bpm = 120f;
    public float distanceUnit = 1f;
    public int noteDirection = 1;
    [SerializeField] private float beatsBeforeStart = 0f;

    [Header("Audio Tracks")]
    [SerializeField] private AudioClip startingAudio;
    [SerializeField] private AudioClip mainSongAudio;
    [SerializeField] private AudioClip endingAudio;

    [Header("Timing Settings")]
    [SerializeField] private float startDelay = 0f;

    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;

    [Header("Done Sequence")]
    public GameObject doneSequence;
    public int nextScene;

    private bool isPlaying = false;
    private float gameTime = 0f;
    private float movementSpeed;
    private GamePhase currentPhase = GamePhase.Waiting;

    public float CurrentGameTime => gameTime;
    public bool IsPlaying => isPlaying;
    public GamePhase CurrentPhase => currentPhase;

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
        if (notesParentContainer == null)
        {
            Debug.LogError("Notes Parent Container not assigned!");
            return;
        }

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        movementSpeed = - (bpm / 60f) * distanceUnit * noteDirection;
        StartCoroutine(GameSequence());
    }

    void Update()
    {
        if (isPlaying)
        {
            gameTime += Time.deltaTime;
            MoveNotes();
        }
    }

    /// <summary>
    /// Moves all notes in the specified direction
    /// Moves the parent container that holds all notes
    /// </summary>
    void MoveNotes()
    {
        if (!notesParentContainer) return;

        var p = notesParentContainer.anchoredPosition;
        p.y += movementSpeed * Time.deltaTime;
        notesParentContainer.anchoredPosition = p;
    }

    /// <summary>
    /// Main game sequence coroutine - handles all audio phases automatically
    /// </summary>
    IEnumerator GameSequence()
    {
        if (startDelay > 0)
            yield return new WaitForSeconds(startDelay);

        if (startingAudio != null)
        {
            currentPhase = GamePhase.StartingAudio;
            audioSource.clip = startingAudio;
            audioSource.Play();
            OnStartingAudioBegin?.Invoke();
            yield return new WaitForSeconds(startingAudio.length);
        }

        if (mainSongAudio != null)
        {
            currentPhase = GamePhase.MainSong;
            audioSource.clip = mainSongAudio;
            audioSource.Play();
            OnMainSongBegin?.Invoke();
            if (beatsBeforeStart > 0)
            {
                float waitTime = (beatsBeforeStart / bpm) * 60f; // Convert beats to seconds
                yield return new WaitForSeconds(waitTime);
            }

            isPlaying = true;
            gameTime = 0f;
            float remainingTime = mainSongAudio.length - (beatsBeforeStart > 0 ? (beatsBeforeStart / bpm) * 60f : 0f);
            yield return new WaitForSeconds(remainingTime);
            isPlaying = false;
        }
        else
        {
            currentPhase = GamePhase.MainSong;
            isPlaying = true;
            OnMainSongBegin?.Invoke();
        }

        if (endingAudio != null)
        {
            currentPhase = GamePhase.EndingAudio;
            audioSource.clip = endingAudio;
            audioSource.Play();
            doneSequence.SetActive(true);
            yield return new WaitForSeconds(endingAudio.length);
        }

        currentPhase = GamePhase.Finished;
        //OnSongComplete?.Invoke();
        FinishScene();
        //FindObjectOfType<LevelLoader>().LoadIndexLevel(nextScene);
    }

    /// <summary>
    /// Called when the song sequence is complete
    /// Can be extended to handle scene transitions, scoring screens, etc.
    /// </summary>
    void FinishScene()
    {
        string name = FindObjectOfType<MidiNoteSpawner>().getSongName();
        // int score = FindObjectOfType<NoteInputDetector>().getScore();
        // int combo = FindObjectOfType<NoteInputDetector>().getCombo();
         int score = FindObjectOfType<ButtonBasedNoteInputDetector>().getScore();
        int combo = FindObjectOfType<ButtonBasedNoteInputDetector>().getCombo();

        GameManager.Instance.SetSessionData(name, score, combo);

        if (GameManager.Instance.IsTopScore())
        {
            ScoreManager.Instance.AddScore(name, score, combo);
        }

        FindObjectOfType<LevelLoader>().LoadIndexLevel(nextScene);
    }

    /// <summary>
    /// Example method for loading next scene after delay
    /// </summary>
    //IEnumerator LoadNextSceneAfterDelay(float delay)
    //{
    //    yield return new WaitForSeconds(delay);
    //    // UnityEngine.SceneManagement.SceneManager.LoadScene("MenuScene");
    //}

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
            return notesParentContainer.anchoredPosition.y;
        return 0f;
    }
}