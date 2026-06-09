# VR MIDI Piano

A Meta Quest 1 VR piano you play with controller-laser "laser tag" —
press the trigger to ring the key your laser is pointing at. Notes are
sent over Bluetooth Classic Serial to an ESP32-S3 bridge that re-emits
them as **class-compliant USB MIDI** for any DAW.

```
┌──────────────────────┐   BT SPP    ┌──────────────────┐   USB MIDI    ┌─────────┐
│ Quest 1 (Unity app)  │ ───────────▶│ ESP32-S3 bridge  │──────────────▶│   DAW   │
└──────────────────────┘             └──────────────────┘               └─────────┘
```

- 88-key piano (MIDI A0..C8)
- ≤50 ms end-to-end latency target (USB MIDI path)
- Per-key paint with 12 palette colors, persisted to `PlayerPrefs`
- Optional WS2812B LED strip mirrors the VR keyboard
- Optional SSD1306 OLED status display
- Optional sustain pedal on GPIO 4 → CC#64

## Layout

```
VRMIDIPiano/
├── docs/
│   └── architecture/      ← system-design.md, protocol.md, midi-mapping.md
├── esp32-firmware/
│   ├── platformio.ini
│   └── src/               ← main.cpp, Protocol.h, MidiOut.cpp, LedStrip.cpp, Display.cpp
├── unity-app/
│   └── Assets/
│       ├── Scripts/       ← VRPianoController.cs, PianoLayout.cs, RaycastPointer.cs, ...
│       └── Plugins/Android/  ← BluetoothMidiBridge.java + AndroidManifest.xml
├── mcp-integration/
│   ├── prompts/           ← reusable mcp-prompts templates
│   └── workflows/         ← development-pipeline.md
└── tests/                 ← integration-test-plan.md, latency-benchmark.csv (filled at run-time)
```

## Build & flash — ESP32-S3

```bash
cd esp32-firmware
pio run -t upload          # flash via native USB
pio device monitor -b 115200
```

You should see `[boot] ready as 'VRPiano-Bridge'` and the device should
enumerate over USB as a MIDI device.

## Build — Quest 1 APK

1. Open `unity-app/` with **Unity 2021.3 LTS**.
2. Install the **Meta XR All-in-One SDK** from the Package Manager.
3. Switch platform: *Build Settings → Android*, **IL2CPP** + **ARM64**,
   minimum API **29**.
4. Drop the prebuilt **`BluetoothMidiBridge.aar`** into
   `Assets/Plugins/Android/` (build it from
   `Assets/Plugins/Android/BluetoothMidiBridge.java`).
5. Create a scene with:
   - `OVRCameraRig`
   - `VRPiano` empty GameObject — attach `VRPianoController` +
     `BluetoothMidiClient` + child `PianoLayout`.
   - Two `RaycastPointer` MonoBehaviours on the left and right
     `OVRControllerPrefab` children. Wire them in the inspector.
   - A small swatch sphere on either controller → `ColorPicker`.
6. Build & deploy: *Build Settings → Build And Run* with the Quest in
   developer mode and connected by USB.

## Pair & play

1. On the Quest: *Settings → Devices → Bluetooth → Pair* with
   `VRPiano-Bridge`.
2. Launch the app. The red HUD ring should turn green when the SPP
   socket connects.
3. In your DAW, select the `VRPiano-Bridge` USB MIDI input and arm a
   track. Pull the trigger on a key.

## Latency check

Use **MIDI-OX** (Windows) or `aseqdump` (Linux) on the host and the
built-in BT timestamping in `BluetoothMidiClient` to measure RTT. The
**Ping** packet (TYPE 0x05) round-trips through the firmware unchanged
so you can compute one-way latency cleanly.

## Status

| Component             | State          |
|-----------------------|----------------|
| Architecture & protocol | ✅ docs/architecture/* |
| ESP32-S3 firmware     | ✅ esp32-firmware/src/* |
| Unity scripts         | ✅ unity-app/Assets/Scripts/* |
| Android SPP plugin    | ⚠️  Java source ready; .aar must be built once |
| Integration tests     | ✅ tests/integration-test-plan.md |
| MCP prompt templates  | ✅ mcp-integration/prompts/* |

## License

MIT — see `LICENSE` (add one before publishing).
