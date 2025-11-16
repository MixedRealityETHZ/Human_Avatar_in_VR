using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class MidiNoteSpawner : MonoBehaviour
{
    [Header("Song Selection")]
    [Tooltip("Select a song from MidiLibrary")]
    public string selectedSongName = "MySweetBananaEasy";

    [Header("Visual Settings")]
    [Tooltip("Sprite for regular notes (start and end of long notes)")]
    public Sprite noteSprite;

    [Tooltip("Color for normal/short notes")]
    public Color normalNoteColor = Color.white;

    [Tooltip("Color for start and end of long notes")]
    public Color longNoteColor = Color.cyan;

    [Tooltip("Size of each note in units")]
    public float noteSize = 1f;

    [Tooltip("Distance unit - each note/silence occupies this space")]
    public float distanceUnit = 1f;

    [Tooltip("Color of the note trail for long notes")]
    public Color trailColor = Color.white;

    [Tooltip("Width of the trail line")]
    public float trailWidth = 0.2f;

    [Header("Gameplay Settings")]
    [Tooltip("Y position of the hit window")]
    public float hitWindowY = 0f;

    [Tooltip("Z position of the notes")]
    public float notesZ = 0f;

    [Tooltip("Direction notes move: 1 = downward (from top), -1 = upward (from bottom)")]
    public int noteDirection = 1;

    [Header("Canvas")]
    [Tooltip("Canvas where notes will be spawned")]
    //public Canvas targetCanvas;
    public RectTransform targetCanvas;

    [Header("Track Separation")]
    [Tooltip("Horizontal offset for right hand track")]
    public float rightHandXOffset = 2f;

    [Tooltip("Horizontal offset for left hand track")]
    public float leftHandXOffset = -2f;

    // Internal data
    private List<MidiNote> rightHandNotes;
    private List<MidiNote> leftHandNotes;
    private GameObject rightHandContainer;
    private GameObject leftHandContainer;

    void Start()
    {
        if (targetCanvas == null)
        {
            Debug.LogError("Target Canvas not assigned!");
            return;
        }

        if (noteSprite == null)
        {
            Debug.LogError("Note Sprite not assigned!");
            return;
        }

        LoadAndParseSong();
        GenerateNoteObjects();
    }

    /// <summary>
    /// Loads the selected song from MidiLibrary and parses it
    /// </summary>
    void LoadAndParseSong()
    {
        // Get the byte array from MidiLibrary using reflection
        Type midiLibraryType = Type.GetType("MidiLibrary");
        if (midiLibraryType == null)
        {
            Debug.LogError("MidiLibrary class not found!");
            return;
        }

        FieldInfo field = midiLibraryType.GetField(selectedSongName, BindingFlags.Public | BindingFlags.Static);
        if (field == null)
        {
            Debug.LogError($"Song '{selectedSongName}' not found in MidiLibrary!");
            ListAvailableSongs();
            return;
        }

        byte[] midiData = field.GetValue(null) as byte[];
        if (midiData == null)
        {
            Debug.LogError($"Failed to load song data for '{selectedSongName}'");
            return;
        }

        // Parse the MIDI data
        MidiParser parser = new MidiParser();
        List<MidiNote> allNotes = parser.ParseMidiData(midiData);

        // Separate notes by track
        rightHandNotes = new List<MidiNote>();
        leftHandNotes = new List<MidiNote>();

        foreach (var note in allNotes)
        {
            if (note.TrackIndex == 0)
                rightHandNotes.Add(note);
            else if (note.TrackIndex == 1)
                leftHandNotes.Add(note);
        }

        Debug.Log($"Loaded '{selectedSongName}' - Right: {rightHandNotes.Count} notes, Left: {leftHandNotes.Count} notes");
    }

    /// <summary>
    /// Lists all available songs in MidiLibrary
    /// </summary>
    void ListAvailableSongs()
    {
        Type midiLibraryType = Type.GetType("MidiLibrary");
        if (midiLibraryType == null) return;

        FieldInfo[] fields = midiLibraryType.GetFields(BindingFlags.Public | BindingFlags.Static);
        Debug.Log("Available songs in MidiLibrary:");
        foreach (var field in fields)
        {
            if (field.FieldType == typeof(byte[]))
            {
                Debug.Log($"  - {field.Name}");
            }
        }
    }

    /// <summary>
    /// Generates note GameObjects for both hands
    /// </summary>
    void GenerateNoteObjects()
    {
        // Create containers for organization
        rightHandContainer = new GameObject("RightHandNotes");
        rightHandContainer.transform.SetParent(targetCanvas.transform, false);

        leftHandContainer = new GameObject("LeftHandNotes");
        leftHandContainer.transform.SetParent(targetCanvas.transform, false);

        // Generate notes for each hand
        GenerateTrackNotes(rightHandNotes, rightHandContainer, rightHandXOffset, "Right");
        GenerateTrackNotes(leftHandNotes, leftHandContainer, leftHandXOffset, "Left");
    }

    /// <summary>
    /// Generates note objects for a single track
    /// </summary>
    void GenerateTrackNotes(List<MidiNote> notes, GameObject container, float xOffset, string handName)
    {
        if (notes.Count == 0) return;

        // Calculate a consistent time-to-distance scale
        // Find the shortest meaningful gap between notes to use as our base unit
        float minNoteDuration = GetMinimumNoteDuration(notes);
        float timePerUnit = minNoteDuration; // Each unit represents the shortest note duration

        // Calculate starting position (one unit before hit window)
        float startY = hitWindowY - (noteDirection * distanceUnit);
        float currentY = startY;

        for (int i = 0; i < notes.Count; i++)
        {
            MidiNote note = notes[i];

            // Calculate position based on absolute start time
            // Convert note start time to Y position
            float noteY = startY + (noteDirection * (note.StartTime / timePerUnit) * distanceUnit);

            // Determine if this is a long note (duration longer than 1.5x minimum)
            bool isLongNote = note.Duration > minNoteDuration * 1.5f;

            if (isLongNote)
            {
                // Create long note with start, trail, and end
                CreateLongNote(note, container, xOffset, noteY, handName, i, note.Duration / timePerUnit);
            }
            else
            {
                // Create simple note
                CreateSimpleNote(note, container, xOffset, noteY, handName, i);
            }
        }
    }

    /// <summary>
    /// Creates a simple note GameObject
    /// </summary>
    void CreateSimpleNote(MidiNote note, GameObject container, float xOffset, float yPos, string handName, int index)
    {
        GameObject noteObj = new GameObject($"{handName}_Note_{index}");
        noteObj.transform.SetParent(container.transform, false);

        // Add Image component
        Image image = noteObj.AddComponent<Image>();
        image.sprite = noteSprite;
        image.color = normalNoteColor;
        image.preserveAspect = true;

        // Set RectTransform
        RectTransform rectTransform = noteObj.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = new Vector2(xOffset, yPos);
        rectTransform.sizeDelta = new Vector2(noteSize * 100f, noteSize * 100f); // Scale for UI

        // Set Z position
        Vector3 pos = rectTransform.localPosition;
        pos.z = notesZ;
        rectTransform.localPosition = pos;

        // Store note data
        NoteData noteData = noteObj.AddComponent<NoteData>();
        noteData.midiNote = note;
        noteData.isLongNote = false;
    }

    /// <summary>
    /// Creates a long note with start, trail, and end
    /// </summary>
    void CreateLongNote(MidiNote note, GameObject container, float xOffset, float yPos, string handName, int index, float durationInUnits)
    {
        // Calculate length based on actual note duration
        // Subtract one unit so the end note doesn't overlap with the next note
        float totalLength = (durationInUnits - 1f) * distanceUnit;

        // Ensure minimum length for long notes
        totalLength = Mathf.Max(totalLength, distanceUnit);

        // Create container for long note
        GameObject longNoteContainer = new GameObject($"{handName}_LongNote_{index}");
        longNoteContainer.transform.SetParent(container.transform, false);

        RectTransform containerRect = longNoteContainer.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0.5f);
        containerRect.anchorMax = new Vector2(0.5f, 0.5f);
        containerRect.pivot = new Vector2(0.5f, 0.5f);
        containerRect.anchoredPosition = new Vector2(xOffset, yPos);

        // Set Z position for container
        Vector3 containerPos = containerRect.localPosition;
        containerPos.z = notesZ;
        containerRect.localPosition = containerPos;

        // Create start note
        GameObject startNote = new GameObject("StartNote");
        startNote.transform.SetParent(longNoteContainer.transform, false);
        Image startImage = startNote.AddComponent<Image>();
        startImage.sprite = noteSprite;
        startImage.color = longNoteColor;
        startImage.preserveAspect = true;

        RectTransform startRect = startNote.GetComponent<RectTransform>();
        startRect.anchorMin = new Vector2(0.5f, 0.5f);
        startRect.anchorMax = new Vector2(0.5f, 0.5f);
        startRect.pivot = new Vector2(0.5f, 0.5f);
        startRect.anchoredPosition = Vector2.zero;
        startRect.sizeDelta = new Vector2(noteSize * 100f, noteSize * 100f);

        // Create trail (using Image as a stretched rectangle)
        GameObject trail = new GameObject("Trail");
        trail.transform.SetParent(longNoteContainer.transform, false);
        Image trailImage = trail.AddComponent<Image>();
        trailImage.color = trailColor;

        RectTransform trailRect = trail.GetComponent<RectTransform>();
        trailRect.anchorMin = new Vector2(0.5f, 0.5f);
        trailRect.anchorMax = new Vector2(0.5f, 0.5f);
        trailRect.pivot = new Vector2(0.5f, 0.5f);

        // Calculate trail length (distance between start and end, minus the note sizes)
        float trailLength = totalLength - (noteSize * 100f);

        // Position trail in the middle between start and end notes
        float trailYOffset = noteDirection * (totalLength / 2f);
        trailRect.anchoredPosition = new Vector2(0, trailYOffset);
        trailRect.sizeDelta = new Vector2(trailWidth * 100f, trailLength);

        // Create end note
        GameObject endNote = new GameObject("EndNote");
        endNote.transform.SetParent(longNoteContainer.transform, false);
        Image endImage = endNote.AddComponent<Image>();
        endImage.sprite = noteSprite;
        endImage.color = longNoteColor;
        endImage.preserveAspect = true;

        RectTransform endRect = endNote.GetComponent<RectTransform>();
        endRect.anchorMin = new Vector2(0.5f, 0.5f);
        endRect.anchorMax = new Vector2(0.5f, 0.5f);
        endRect.pivot = new Vector2(0.5f, 0.5f);
        endRect.anchoredPosition = new Vector2(0, noteDirection * totalLength);
        endRect.sizeDelta = new Vector2(noteSize * 100f, noteSize * 100f);

        // Store note data
        NoteData noteData = longNoteContainer.AddComponent<NoteData>();
        noteData.midiNote = note;
        noteData.isLongNote = true;
    }

    /// <summary>
    /// Calculates the minimum note duration to use as timing base
    /// </summary>
    float GetMinimumNoteDuration(List<MidiNote> notes)
    {
        if (notes.Count == 0) return 1f;

        float minDuration = float.MaxValue;
        foreach (var note in notes)
        {
            if (note.Duration < minDuration)
                minDuration = note.Duration;
        }

        // Also check gaps between notes
        for (int i = 1; i < notes.Count; i++)
        {
            float gap = notes[i].StartTime - (notes[i - 1].StartTime + notes[i - 1].Duration);
            if (gap > 0.01f && gap < minDuration) // Ignore very tiny gaps (timing artifacts)
                minDuration = gap;
        }

        return minDuration > 0 ? minDuration : 1f;
    }

    /// <summary>
    /// Calculates average note duration for spacing
    /// </summary>
    float GetAverageNoteDuration(List<MidiNote> notes)
    {
        if (notes.Count == 0) return 1f;

        float totalDuration = 0f;
        foreach (var note in notes)
        {
            totalDuration += note.Duration;
        }

        return totalDuration / notes.Count;
    }

    /// <summary>
    /// Helper to get notes list from container name
    /// </summary>
    List<MidiNote> GetNotesList(GameObject container)
    {
        if (container.name.Contains("Right"))
            return rightHandNotes;
        return leftHandNotes;
    }

    /// <summary>
    /// Public method to reload with a different song
    /// </summary>
    public void LoadSong(string songName)
    {
        selectedSongName = songName;

        // Clear existing notes
        if (rightHandContainer != null) Destroy(rightHandContainer);
        if (leftHandContainer != null) Destroy(leftHandContainer);

        LoadAndParseSong();
        GenerateNoteObjects();
    }
}

/// <summary>
/// Component to store MIDI note data on GameObjects
/// </summary>
public partial class NoteData : MonoBehaviour
{
    public MidiNote midiNote;
    public bool isLongNote;
}