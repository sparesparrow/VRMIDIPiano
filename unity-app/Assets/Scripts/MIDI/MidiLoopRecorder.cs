using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace VRMIDIPiano
{
    [Serializable]
    public struct MidiLoopEvent
    {
        public float TimeSeconds;
        public int MidiNote;
        public int Sequence;
        public int Velocity;
        public byte Command;

        public MidiLoopEvent(float timeSeconds, int midiNote, int velocity, byte command, int sequence)
        {
            TimeSeconds = timeSeconds;
            MidiNote = midiNote;
            Velocity = velocity;
            Command = command;
            Sequence = sequence;
        }
    }

    /// <summary>
    /// Records live VR piano note events into a quantized MIDI loop and replays them through
    /// the selected controller transport without adding firmware dependencies.
    /// </summary>
    public sealed class MidiLoopRecorder : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField] private VRPianoController sourceController;

        [Header("Loop clock")]
        [Range(30.0f, 240.0f)]
        [SerializeField] private float bpm = 120.0f;
        [Range(1, 16)]
        [SerializeField] private int bars = 4;
        [Range(1, 12)]
        [SerializeField] private int beatsPerBar = 4;
        [SerializeField] private bool quantizeToSixteenth = true;

        [Header("Behavior")]
        [SerializeField] private bool recordOnStart;
        [SerializeField] private bool playOnStopRecording = true;
        [SerializeField] private int maxEvents = 512;
        [SerializeField] private bool logStateChanges;

        private readonly List<MidiLoopEvent> events = new List<MidiLoopEvent>();
        private readonly MidiLoopPlayback playback = new MidiLoopPlayback();
        private readonly HashSet<int> activePlaybackNotes = new HashSet<int>();

        private bool isDispatchingPlayback;
        private bool isPlaying;
        private bool isRecording;
        private bool needsSort;
        private int nextSequence;
        private float recordingStartTime;

        public bool IsPlaying { get { return isPlaying; } }
        public bool IsRecording { get { return isRecording; } }
        public int EventCount { get { return events.Count; } }

        public float LoopLengthSeconds
        {
            get { return Mathf.Max(0.1f, (60.0f / Mathf.Max(1.0f, bpm)) * beatsPerBar * bars); }
        }

        private void Awake()
        {
            ResolveSourceController();
        }

        private void OnEnable()
        {
            ResolveSourceController();
            if (sourceController != null)
            {
                sourceController.OnNoteOn.AddListener(CaptureNoteOn);
                sourceController.OnNoteOff.AddListener(CaptureNoteOff);
            }
        }

        private void Start()
        {
            if (recordOnStart)
            {
                StartRecording(true);
            }
        }

        private void Update()
        {
            if (!isPlaying)
            {
                return;
            }

            EnsureSorted();
            playback.Advance(Time.deltaTime, LoopLengthSeconds, events, DispatchPlaybackEvent);
        }

        private void OnDisable()
        {
            if (sourceController != null)
            {
                sourceController.OnNoteOn.RemoveListener(CaptureNoteOn);
                sourceController.OnNoteOff.RemoveListener(CaptureNoteOff);
            }

            StopPlayback();
            isRecording = false;
        }

        public void StartRecording()
        {
            StartRecording(true);
        }

        public void StartRecording(bool clearExisting)
        {
            if (clearExisting)
            {
                Clear();
            }

            recordingStartTime = Time.time;
            isRecording = true;
            LogState("Loop recording started.");
        }

        public void StartOverdub()
        {
            StartRecording(false);
        }

        public void StopRecording()
        {
            isRecording = false;
            EnsureSorted();
            LogState("Loop recording stopped with " + events.Count + " events.");

            if (playOnStopRecording && events.Count > 0)
            {
                StartPlayback();
            }
        }

        public void ToggleRecording()
        {
            if (isRecording)
            {
                StopRecording();
            }
            else
            {
                StartRecording(events.Count == 0);
            }
        }

        public void StartPlayback()
        {
            if (events.Count == 0)
            {
                return;
            }

            EnsureSorted();
            playback.Reset(events, 0.0f);
            isPlaying = true;
            LogState("Loop playback started.");
        }

        public void StopPlayback()
        {
            if (!isPlaying && activePlaybackNotes.Count == 0)
            {
                return;
            }

            isPlaying = false;
            ReleaseActivePlaybackNotes();
            LogState("Loop playback stopped.");
        }

        public void TogglePlayback()
        {
            if (isPlaying)
            {
                StopPlayback();
            }
            else
            {
                StartPlayback();
            }
        }

        public void Clear()
        {
            StopPlayback();
            events.Clear();
            needsSort = false;
            nextSequence = 0;
        }

        public string ExportCsv()
        {
            EnsureSorted();

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("time_seconds,midi_note,velocity,command");
            for (int index = 0; index < events.Count; index++)
            {
                MidiLoopEvent loopEvent = events[index];
                builder.Append(loopEvent.TimeSeconds.ToString("0.000"));
                builder.Append(',');
                builder.Append(loopEvent.MidiNote);
                builder.Append(',');
                builder.Append(loopEvent.Velocity);
                builder.Append(',');
                builder.Append(loopEvent.Command == MIDIProtocol.CommandNoteOn ? "NOTE_ON" : "NOTE_OFF");
                builder.AppendLine();
            }

            return builder.ToString();
        }

        public string SaveCsvToPersistentDataPath(string fileName)
        {
            string safeFileName = string.IsNullOrEmpty(fileName) ? "vrmidi-loop.csv" : fileName;
            string path = Path.Combine(Application.persistentDataPath, safeFileName);
            File.WriteAllText(path, ExportCsv());
            return path;
        }

        public string SaveCsvToPersistentDataPath()
        {
            return SaveCsvToPersistentDataPath("vrmidi-loop.csv");
        }

        private void CaptureNoteOn(int midiNote, int velocity)
        {
            CaptureEvent(midiNote, Mathf.Clamp(velocity, 1, 127), MIDIProtocol.CommandNoteOn);
        }

        private void CaptureNoteOff(int midiNote)
        {
            CaptureEvent(midiNote, 0, MIDIProtocol.CommandNoteOff);
        }

        private void CaptureEvent(int midiNote, int velocity, byte command)
        {
            if (!isRecording || isDispatchingPlayback || events.Count >= maxEvents)
            {
                return;
            }

            float timeSeconds = QuantizeTime(Mathf.Repeat(Time.time - recordingStartTime, LoopLengthSeconds));
            events.Add(new MidiLoopEvent(
                timeSeconds,
                Mathf.Clamp(midiNote, MIDIProtocol.LowestPianoNote, MIDIProtocol.HighestPianoNote),
                velocity,
                command,
                nextSequence++));
            needsSort = true;
        }

        private float QuantizeTime(float timeSeconds)
        {
            if (!quantizeToSixteenth)
            {
                return timeSeconds;
            }

            float sixteenthSeconds = (60.0f / Mathf.Max(1.0f, bpm)) / 4.0f;
            float quantizedSeconds = Mathf.Round(timeSeconds / sixteenthSeconds) * sixteenthSeconds;
            return Mathf.Repeat(quantizedSeconds, LoopLengthSeconds);
        }

        private void DispatchPlaybackEvent(MidiLoopEvent loopEvent)
        {
            if (sourceController == null)
            {
                return;
            }

            isDispatchingPlayback = true;
            try
            {
                if (loopEvent.Command == MIDIProtocol.CommandNoteOn)
                {
                    activePlaybackNotes.Add(loopEvent.MidiNote);
                    sourceController.PlayNoteOn(loopEvent.MidiNote, loopEvent.Velocity);
                }
                else if (loopEvent.Command == MIDIProtocol.CommandNoteOff)
                {
                    activePlaybackNotes.Remove(loopEvent.MidiNote);
                    sourceController.PlayNoteOff(loopEvent.MidiNote);
                }
            }
            finally
            {
                isDispatchingPlayback = false;
            }
        }

        private void ReleaseActivePlaybackNotes()
        {
            if (sourceController == null || activePlaybackNotes.Count == 0)
            {
                activePlaybackNotes.Clear();
                return;
            }

            isDispatchingPlayback = true;
            try
            {
                foreach (int midiNote in activePlaybackNotes)
                {
                    sourceController.PlayNoteOff(midiNote);
                }
            }
            finally
            {
                activePlaybackNotes.Clear();
                isDispatchingPlayback = false;
            }
        }

        private void EnsureSorted()
        {
            if (!needsSort)
            {
                return;
            }

            events.Sort(CompareLoopEvents);
            needsSort = false;
        }

        private static int CompareLoopEvents(MidiLoopEvent left, MidiLoopEvent right)
        {
            int timeComparison = left.TimeSeconds.CompareTo(right.TimeSeconds);
            if (timeComparison != 0)
            {
                return timeComparison;
            }

            return left.Sequence.CompareTo(right.Sequence);
        }

        private void ResolveSourceController()
        {
            if (sourceController != null)
            {
                return;
            }

            sourceController = GetComponent<VRPianoController>();
            if (sourceController == null)
            {
                sourceController = FindObjectOfType<VRPianoController>();
            }
        }

        private void LogState(string message)
        {
            if (logStateChanges)
            {
                Debug.Log("MidiLoopRecorder: " + message);
            }
        }
    }
}