# Fast MIDI / Hardware Frame

Fixed 5-byte frame optimized for Quest-to-ESP32 low-latency streams.

| Byte | Name | Description |
|---|---|---|
| 0 | start | `0xA5` |
| 1 | data1 | MIDI note, controller number, or hardware address, 0-127 |
| 2 | data2 | velocity/value/packed payload, 0-127 |
| 3 | command | command byte |
| 4 | end | `0x5A` |

## Commands

| Command | Name | Meaning |
|---:|---|---|
| `0x80` | `NOTE_OFF` | MIDI note off |
| `0x90` | `NOTE_ON` | MIDI note on; velocity 0 is note off |
| `0xB0` | `CONTROL_CHANGE` | MIDI control change |
| `0xC1` | `KEY_COLOR` | Hardware LED key color update; `data1=note`, `data2=RGB332` |

## RGB332 packing

`KEY_COLOR` uses 7-bit-safe RGB332 packing with the top bit cleared:

```text
bit 6..4 = red   / 3 bits
bit 3..1 = green / 3 bits
bit 0    = blue  / 1 bit
```

This keeps frames compatible with transports or parsers that assume 7-bit payload bytes.