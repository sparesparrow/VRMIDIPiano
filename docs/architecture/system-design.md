# VR MIDI Piano Controller — System Design

## Target architecture

```mermaid
flowchart LR
    Quest[Meta Quest Unity app] -->|5-byte binary frame| Transport{Transport}
    Transport -->|Bluetooth Classic SPP| ESP32Classic[ESP32 Classic SPP]
    Transport -->|UDP 5004| ESP32S3[ESP32-S3 Wi-Fi AP]
    ESP32Classic -->|DIN MIDI / serial bridge| DAW[PC DAW]
    ESP32S3 -->|USB MIDI device| DAW
```

## Critical hardware constraint

ESP32-S3 has native USB device support, but it does **not** support Bluetooth Classic SPP. Quest 1 also cannot rely on BLE-MIDI. The implementation therefore supports two deployment paths:

1. **Quest Bluetooth SPP → classic ESP32 → DIN/serial MIDI** for Bluetooth validation.
2. **Quest UDP → ESP32-S3 → native USB MIDI** for the production USB-MIDI path.

Use `BluetoothMIDI` in Unity for path 1 and `UdpMIDI` for path 2.

## Binary protocol

All note/control messages use a fixed 5-byte frame:

| Byte | Name | Description |
|---|---|---|
| 0 | `0xA5` | Start marker |
| 1 | `data1` | MIDI note or controller number, clamped to 0-127 |
| 2 | `data2` | Velocity or controller value, clamped to 0-127 |
| 3 | `command` | `0x90` note on, `0x80` note off, `0xB0` CC |
| 4 | `0x5A` | End marker |

`NOTE_ON` with velocity 0 is treated as `NOTE_OFF` by the ESP32 firmware.

## Latency budget

| Segment | Target |
|---|---:|
| Quest trigger + raycast | 1 frame at 72 Hz: <=13.9 ms |
| Unity frame serialization | <1 ms |
| Bluetooth SPP or UDP transport | 2-15 ms typical |
| ESP32 parse + MIDI write | <2 ms |
| USB/DIN MIDI to DAW | 1-10 ms |
| **Total** | **<50 ms** |

## Unity components

- `VRPianoController`: raycasts from a controller transform, handles trigger hysteresis, and sends note on/off.
- `PianoKey`: per-key MIDI note assignment, persisted color assignment, and hover/pressed visuals.
- `PianoKeyboardBuilder`: creates an 88-key A0-C8 keyboard from white/black prefabs.
- `BluetoothMIDI`: Android Java plugin wrapper for bonded SPP devices.
- `UdpMIDI`: UDP sender for ESP32-S3 Wi-Fi builds.
- `ColorPicker`: palette model for color assignment mode.

## ESP32 components

- Shared frame parser for SPP and UDP byte streams.
- USB MIDI output through TinyUSB/MIDI Library when `USE_USB_MIDI=1`.
- DIN/serial MIDI fallback on `Serial1` when `USE_USB_MIDI=0`.
- Wi-Fi AP fallback (`VRMIDI-ESP32`, password `vrmidi123`) when no station credentials are compiled in.