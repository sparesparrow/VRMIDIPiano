# Extended XR Event Frame

Planned richer frame for non-realtime events shared across Unity, Unreal, and installation hardware.

| Field | Size | Purpose |
|---|---:|---|
| start | 1 byte | `0xA5` |
| type | 1 byte | MIDI, LED, haptic, telemetry, gameplay event |
| channel | 1 byte | logical source/channel |
| length | 1 byte | payload size, 0-32 |
| payload | 0-32 bytes | event-specific payload |
| crc8 | 1 byte | corruption detection |
| end | 1 byte | `0x5A` |

Use the fixed 5-byte fast frame for note-on/note-off. Use this extended frame for lower-rate scene state, 1984 suspicion events, portal triggers, LED palettes, and diagnostics.