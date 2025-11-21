using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NoteData : MonoBehaviour
{
    // base data
    public MidiNote midiNote;
    public bool isLongNote;

    // long-note runtime state
    public bool startHit = false;
    public bool missedStart = false;
    public int noteWorth = 1;
    public float startHitPosition = 0f;
    public float startEndDistance = 0f;
}