using System.Collections.Generic;
using UnityEngine;

public class MidiNote
{
    public int NoteNumber;        // MIDI note number (0-127)
    public float StartTime;       // Time in seconds when note starts
    public float Duration;        // Duration in seconds
    public int Velocity;          // Note velocity (0-127)
    public int TrackIndex;        // Which track this note came from (0 or 1)
}

public class MidiParser
{
    private int ticksPerQuarterNote;
    private float microsecondsPerQuarterNote = 500000; // Default 120 BPM

    // New method to parse directly from byte array
    public List<MidiNote> ParseMidiData(byte[] midiData)
    {
        List<MidiNote> notes = new List<MidiNote>();

        int position = 0;

        // Parse Header Chunk
        if (!ReadChunkType(midiData, ref position, "MThd"))
        {
            Debug.LogError("Invalid MIDI file: Missing header");
            return notes;
        }

        int headerLength = ReadInt32(midiData, ref position);
        int format = ReadInt16(midiData, ref position);
        int trackCount = ReadInt16(midiData, ref position);
        ticksPerQuarterNote = ReadInt16(midiData, ref position);

        Debug.Log($"MIDI Format: {format}, Tracks: {trackCount}, Ticks/Quarter: {ticksPerQuarterNote}");

        // Parse Track Chunks
        for (int track = 0; track < trackCount; track++)
        {
            if (!ReadChunkType(midiData, ref position, "MTrk"))
            {
                Debug.LogError($"Invalid track {track}");
                continue;
            }

            int trackLength = ReadInt32(midiData, ref position);
            int trackEnd = position + trackLength;

            ParseTrack(midiData, ref position, trackEnd, notes, track);
        }

        return notes;
    }

    private void ParseTrack(byte[] data, ref int position, int trackEnd, List<MidiNote> notes, int trackIndex)
    {
        int currentTick = 0;
        Dictionary<int, (int tick, int velocity)> activeNotes = new Dictionary<int, (int, int)>();
        int runningStatus = 0;

        while (position < trackEnd)
        {
            // Read delta time (variable length)
            int deltaTime = ReadVariableLength(data, ref position);
            currentTick += deltaTime;

            // Read event type
            byte eventByte = data[position];

            // Handle running status (MIDI compression technique)
            int statusByte;
            if ((eventByte & 0x80) == 0)
            {
                // Running status - reuse previous status
                statusByte = runningStatus;
            }
            else
            {
                statusByte = eventByte;
                position++;
                runningStatus = statusByte;
            }

            int eventType = statusByte & 0xF0;
            int channel = statusByte & 0x0F;

            switch (eventType)
            {
                case 0x90: // Note On
                    int noteNumber = data[position++];
                    int velocity = data[position++];

                    if (velocity > 0)
                    {
                        // Note starts
                        activeNotes[noteNumber] = (currentTick, velocity);
                    }
                    else
                    {
                        // Velocity 0 means Note Off
                        if (activeNotes.ContainsKey(noteNumber))
                        {
                            CreateNote(noteNumber, activeNotes[noteNumber].tick,
                                      currentTick, activeNotes[noteNumber].velocity, notes, trackIndex);
                            activeNotes.Remove(noteNumber);
                        }
                    }
                    break;

                case 0x80: // Note Off
                    noteNumber = data[position++];
                    velocity = data[position++];

                    if (activeNotes.ContainsKey(noteNumber))
                    {
                        CreateNote(noteNumber, activeNotes[noteNumber].tick,
                                  currentTick, activeNotes[noteNumber].velocity, notes, trackIndex);
                        activeNotes.Remove(noteNumber);
                    }
                    break;

                case 0xB0: // Control Change
                case 0xE0: // Pitch Bend
                    position += 2;
                    break;

                case 0xC0: // Program Change
                case 0xD0: // Channel Pressure
                    position += 1;
                    break;

                case 0xF0: // System Exclusive or Meta Event
                    if (statusByte == 0xFF)
                    {
                        // Meta Event
                        byte metaType = data[position++];
                        int metaLength = ReadVariableLength(data, ref position);

                        if (metaType == 0x51 && metaLength == 3)
                        {
                            // Set Tempo
                            microsecondsPerQuarterNote = (data[position] << 16) |
                                                        (data[position + 1] << 8) |
                                                        data[position + 2];
                            Debug.Log($"Tempo: {60000000f / microsecondsPerQuarterNote} BPM");
                        }

                        position += metaLength;
                    }
                    else if (statusByte == 0xF0 || statusByte == 0xF7)
                    {
                        // SysEx
                        int sysexLength = ReadVariableLength(data, ref position);
                        position += sysexLength;
                    }
                    break;

                default:
                    Debug.LogWarning($"Unknown event type: 0x{eventType:X2}");
                    break;
            }
        }
    }

    private void CreateNote(int noteNumber, int startTick, int endTick, int velocity, List<MidiNote> notes, int trackIndex)
    {
        float startTime = TicksToSeconds(startTick);
        float endTime = TicksToSeconds(endTick);

        MidiNote note = new MidiNote
        {
            NoteNumber = noteNumber,
            StartTime = startTime,
            Duration = endTime - startTime,
            Velocity = velocity,
            TrackIndex = trackIndex
        };

        notes.Add(note);
    }

    private float TicksToSeconds(int ticks)
    {
        // Convert MIDI ticks to seconds
        float secondsPerTick = (microsecondsPerQuarterNote / 1000000f) / ticksPerQuarterNote;
        return ticks * secondsPerTick;
    }

    // Helper methods for reading binary data
    private bool ReadChunkType(byte[] data, ref int position, string expectedType)
    {
        string chunkType = System.Text.Encoding.ASCII.GetString(data, position, 4);
        position += 4;
        return chunkType == expectedType;
    }

    private int ReadInt32(byte[] data, ref int position)
    {
        int value = (data[position] << 24) | (data[position + 1] << 16) |
                   (data[position + 2] << 8) | data[position + 3];
        position += 4;
        return value;
    }

    private int ReadInt16(byte[] data, ref int position)
    {
        int value = (data[position] << 8) | data[position + 1];
        position += 2;
        return value;
    }

    private int ReadVariableLength(byte[] data, ref int position)
    {
        int value = 0;
        byte currentByte;

        do
        {
            currentByte = data[position++];
            value = (value << 7) | (currentByte & 0x7F);
        }
        while ((currentByte & 0x80) != 0);

        return value;
    }
}