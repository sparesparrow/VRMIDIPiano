# VRMIDIPiano Progress

## Completed

- Added shared 5-byte Quest-to-ESP32 MIDI protocol.
- Implemented Unity VR piano interaction, persisted key colors, keyboard builder, color picker, Bluetooth SPP, and UDP MIDI transports.
- Implemented Android Java Bluetooth bridge and Android permissions manifest.
- Implemented ESP32 firmware parser with conditional Bluetooth SPP, UDP input, USB MIDI, and DIN/serial fallback.
- Added architecture, Quest deployment, CI/release, review, and test documentation.
- Added Python protocol reference tests.
- Extracted shared `XRHardwareBridge` package with protocol docs, Unity package, Python protocol module, and packet replay CLI.
- Added `KEY_COLOR` frames for Unity color assignment to ESP32 WS2812/NeoPixel LED sync.
- Added Quest-safe `ResonantPianoVisualizer` for cymatics-style note wavefronts.
- Added Quest-side `MidiLoopRecorder` and `MidiLoopPlayback` for quantized MIDI phrase loops,
  overdub-safe playback dispatch, active-note cleanup, and CSV timing export.

## Validation

- `python -m pytest tests` passes: 11 tests.
- Packet replay CLI help command runs successfully.
- VS Code static diagnostics reported no C# errors for the Unity scripts and shared package runtime.
- PlatformIO is available in the workspace venv; both ESP32 firmware environments were validated
    before the Unity-only loop recorder change, and no firmware files were touched by this feature.

## Next required on hardware

1. Install/enable PlatformIO and build the selected ESP32 environment.
2. Wire WS2812/NeoPixel strip to `KEY_LED_PIN` or override the pin in PlatformIO build flags.
3. Build the Unity APK and install on Quest.
4. Wire `VRPianoController.OnNoteOn` to `ResonantPianoVisualizer.TriggerNoteOn` in the scene.
5. Execute the latency and 10-minute stress tests.