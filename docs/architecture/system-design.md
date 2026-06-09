# VR MIDI Piano — System Design

End-to-end design for a Meta Quest 1 VR piano whose notes are carried over
Bluetooth Classic Serial to an ESP32-S3, which re-emits them as USB MIDI
(and optionally RTP-MIDI) to a DAW.

```
┌──────────────────────┐    BT Classic SPP    ┌──────────────────┐    USB MIDI    ┌─────────┐
│ Meta Quest 1 (Unity) │ ────────────────────▶│ ESP32-S3 bridge  │──────────────▶│   DAW   │
│  • OVR raycast       │   binary frames      │  • SPP server    │   class       │ (Win/Mac│
│  • PianoKey grid     │   ≤16 B/event        │  • TinyUSB MIDI  │  compliant    │  /Linux)│
│  • ColorPicker       │                      │  • WS2812B out   │               └─────────┘
│  • BluetoothMidi     │                      │  • SSD1306 OLED  │
└──────────────────────┘                      │  • Pedal GPIO    │
                                              └──────────────────┘
                                                       │
                                                       └── (optional) RTP-MIDI over Wi-Fi
```

## Components

### Quest 1 (Unity 2021.3 LTS, Meta XR All-In-One SDK)
- `RaycastPointer` casts `Physics.Raycast` from each `OVRControllerPrefab`
  forward vector each `FixedUpdate` (50 Hz). `LineRenderer` shows the laser.
- `PianoKey` MonoBehaviours sit on 88 white/black key colliders. Hit events
  fire `NoteOn` on trigger pull, `NoteOff` on release. Velocity is derived
  from controller angular velocity at the moment of press (`OVRInput.GetLocalControllerAngularVelocity`).
- `ColorPicker` is a 12-swatch radial menu (thumbstick selects). Selected
  color is painted on the key as it's pressed and stored in `PlayerPrefs`.
- `BluetoothMidiClient` calls into an Android plugin (AAR) over `AndroidJavaObject`
  to open an RFCOMM SPP socket to the ESP32 and write 4–8 byte frames.

### ESP32-S3 (PlatformIO, arduino-esp32 v3.x)
- `BluetoothSerial` library accepts an SPP connection (PIN-less SSP) as
  device name `VRPiano-Bridge`.
- A small framed-packet parser consumes incoming bytes and dispatches
  to `MidiOut`.
- `MidiOut` writes USB-MIDI via `Adafruit_TinyUSB` (ESP32-S3 native USB).
- Optional outputs: `FastLED` drives a WS2812B strip mirroring key colors;
  `Adafruit_SSD1306` shows current note/octave + BT/USB status; a GPIO
  pin reads a sustain pedal and emits CC#64.
- Optional RTP-MIDI over Wi-Fi using `Arduino-AppleMIDI-Library`.

## Latency budget — target ≤ 50 ms

| Stage                                         | Budget | Notes                                                  |
|-----------------------------------------------|-------:|--------------------------------------------------------|
| OVR trigger → Unity `FixedUpdate` callback    |  ~7 ms | 72 Hz frame + half a 50 Hz physics step                |
| Unity → Android SPP write                     |  ~3 ms | JNI call + RFCOMM buffer                               |
| BT Classic over-the-air (one SPP packet)      | 10–20 ms | depends on link quality, retries                     |
| ESP32 BluetoothSerial RX → parser → USB MIDI  |  ~2 ms | parser is O(1) per byte, USB MIDI is double-buffered   |
| USB → DAW (class-compliant on Win/Mac/Linux)  |  ~3 ms | ASIO/CoreAudio low-latency mode                        |
| **Total (typical)**                           | **25–35 ms** | comfortably inside the 50 ms target              |

If RTP-MIDI is used instead of USB, add ~5–15 ms of Wi-Fi jitter; not
recommended for studio work but fine for practice.

## MIDI mapping

- Channel: 1 (configurable per build via `MIDI_CHANNEL`).
- Note range: 21 (A0) – 108 (C8) — full 88-key piano.
- Velocity: 1–127. Calculated as
  `v = clamp(round(64 + 63·tanh(|ω|/4)), 1, 127)` where ω is the
  controller angular velocity magnitude in rad/s at press.
- Sustain: CC#64, value 0 (off) / 127 (on), edge-triggered on GPIO 4.
- Aftertouch / MPE: out of scope for MVP, hooks left in protocol byte 4.

White/black keys are laid out in 12-key octave groups; the scene script
spawns them by index `n ∈ [21,108]` and assigns
- `octave = n/12 − 1`
- `keyClass = n mod 12` (0=C, 1=C#, …, 11=B).

## Binary wire protocol (Quest ⇄ ESP32)

Fixed-length 8-byte frame, little-endian, designed to fit in one SPP
write and one ESP32 RX burst.

```
Offset  Field        Size  Notes
0       START        1     0xA5 (sync byte)
1       VERSION      1     0x01
2       TYPE         1     0x01 NoteOn, 0x02 NoteOff, 0x03 CC,
                          0x04 PitchBend, 0x05 Ping, 0xFE Color,
                          0xFF Error
3       CHANNEL      1     1–16 (low nibble); high nibble reserved
4       DATA1        1     NoteOn/Off: note 0–127
                          CC: controller 0–127
                          Color: key index 0–87
5       DATA2        1     NoteOn: velocity 1–127
                          NoteOff: release velocity 0–127
                          CC: value 0–127
                          Color: palette index 0–11
6       SEQ          1     monotonically increasing sequence for diag
7       END          1     0xC3 (with simple XOR check: SEQ ^ TYPE)
```

The ESP32 verifies `START==0xA5`, `END^SEQ^TYPE==0xC3^SEQ^TYPE` (i.e. END
byte is `0xC3 ^ SEQ ^ TYPE`) and rejects malformed frames silently.
Sequence gaps are logged but not retried (lost notes are preferable to
stale notes in live performance).

## Failure modes

- **BT disconnect**: Quest shows a red HUD ring; reconnect attempted every
  3 s. ESP32 flushes all-notes-off (CC#123) on disconnect to avoid stuck
  notes in the DAW.
- **USB unplug**: ESP32 reboots cleanly on next frame; MIDI buffer is
  re-initialized.
- **Buffer overflow**: oldest events dropped, error LED on; the parser
  resyncs on next `0xA5`.
- **Pedal contact bounce**: software debounced to 5 ms.

## Build & test workflow

1. Flash ESP32-S3 firmware (`pio run -t upload`).
2. Verify USB MIDI device shows up in DAW as `VRPiano-Bridge`.
3. Build Unity APK against Quest 1 (Android, IL2CPP, ARM64).
4. Pair Quest → `VRPiano-Bridge` in Android Bluetooth settings.
5. Launch app; play scales; record MIDI in DAW; measure round-trip
   latency with MIDI-OX or `aseqdump`.
