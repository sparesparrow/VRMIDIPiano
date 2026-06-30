from pathlib import Path


PROJECT_ROOT = Path(__file__).resolve().parents[1]


def read_script(relative_path: str) -> str:
    return (PROJECT_ROOT / relative_path).read_text(encoding="utf-8")


def test_loop_recorder_and_playback_scripts_exist() -> None:
    assert (PROJECT_ROOT / "unity-app/Assets/Scripts/MIDI/MidiLoopRecorder.cs").exists()
    assert (PROJECT_ROOT / "unity-app/Assets/Scripts/MIDI/MidiLoopPlayback.cs").exists()


def test_vr_controller_exposes_loop_playback_hooks() -> None:
    controller = read_script("unity-app/Assets/Scripts/VR/VRPianoController.cs")

    assert "public void PlayNoteOn(int midiNote, int velocity)" in controller
    assert "public void PlayNoteOff(int midiNote)" in controller
    assert "Mathf.Clamp(midiNote, MIDIProtocol.LowestPianoNote" in controller


def test_loop_recorder_captures_live_events_but_not_own_playback() -> None:
    recorder = read_script("unity-app/Assets/Scripts/MIDI/MidiLoopRecorder.cs")

    assert "sourceController.OnNoteOn.AddListener(CaptureNoteOn)" in recorder
    assert "sourceController.OnNoteOff.AddListener(CaptureNoteOff)" in recorder
    assert "isDispatchingPlayback" in recorder
    assert "!isRecording || isDispatchingPlayback" in recorder


def test_loop_recorder_is_quest_safe_without_external_runtime_library() -> None:
    recorder = read_script("unity-app/Assets/Scripts/MIDI/MidiLoopRecorder.cs")
    playback = read_script("unity-app/Assets/Scripts/MIDI/MidiLoopPlayback.cs")

    combined = recorder + playback
    assert "System.Threading" not in combined
    assert "Task" not in combined
    assert "Arduino-AppleMIDI" not in combined
    assert "MIDIUSB_ESP32" not in combined


def test_loop_recorder_supports_csv_export_for_timing_analysis() -> None:
    recorder = read_script("unity-app/Assets/Scripts/MIDI/MidiLoopRecorder.cs")

    assert "ExportCsv()" in recorder
    assert "SaveCsvToPersistentDataPath" in recorder
    assert "time_seconds,midi_note,velocity,command" in recorder