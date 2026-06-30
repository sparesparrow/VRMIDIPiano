# VRMIDIPiano

VR MIDI piano controller for Meta Quest and ESP32.

## What is implemented

- Unity Quest raycast piano interaction.
- 88-key A0-C8 keyboard builder.
- Per-key color assignment.
- 5-byte Quest-to-ESP32 MIDI protocol.
- Bluetooth Classic SPP Android bridge for classic ESP32 validation.
- UDP transport for ESP32-S3 production deployment.
- ESP32 firmware bridge to USB MIDI or DIN/serial MIDI.
- Shared `XRHardwareBridge` protocol/package for future Unity, Unreal, and installation integrations.
- `KEY_COLOR` LED sync frames for physical WS2812/NeoPixel piano feedback.
- Quest-safe resonant/cymatics visualizer component.
- Quest-side MIDI loop recorder/playback for quantized phrase capture and overdub-style practice.
- Protocol tests and deployment documentation.

## Recommended deployment path

Use ESP32-S3 with UDP input and native USB MIDI output:

1. Flash `esp32-firmware` with environment `esp32s3_udp_usb_midi`.
2. Connect Quest to Wi-Fi AP `VRMIDI-ESP32`.
3. In Unity, use `VRPianoController.transportMode = Udp`.
4. Connect ESP32-S3 USB to the DAW PC.
5. Build and install the Quest APK.

See [docs/deployment/meta-quest-deployment.md](docs/deployment/meta-quest-deployment.md).

## Local checks

```powershell
python -m pytest tests
pio run -d esp32-firmware -c esp32-firmware/platformio.example.ini -e esp32s3_udp_usb_midi
```

Packet replay without a headset:

```powershell
c:/Users/312968/projects/.venv/Scripts/python.exe .\packages\xr-hardware-bridge\tools\packet_replay.py --host 192.168.4.1 --sequence 60,64,67,72
```

## Loop recorder

Attach `MidiLoopRecorder` to the same scene as `VRPianoController` to capture live note
events into a four-bar, 120 BPM loop by default. The recorder listens to the controller's
note events, quantizes to sixteenth notes, replays through the existing Bluetooth/UDP
transport, and can export a CSV timing trace to `Application.persistentDataPath` for
latency review. The downloaded AppleMIDI and MIDIUSB_ESP32 libraries remain useful for
transport experiments, but the looper itself is intentionally Quest-side and dependency-free.

If you want a normal `platformio.ini`, run:

```powershell
.\esp32-firmware\setup-platformio.ps1 -Force
```