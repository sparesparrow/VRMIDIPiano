# Wire Protocol — Quest ⇄ ESP32

8-byte fixed frame, little-endian, sent over Bluetooth Classic SPP
(RFCOMM). Designed for one write = one frame, no message reassembly
required by the parser.

```
+------+---------+------+---------+-------+-------+-----+-----+
| 0xA5 | VERSION | TYPE | CHANNEL | DATA1 | DATA2 | SEQ | END |
+------+---------+------+---------+-------+-------+-----+-----+
   0       1        2       3        4       5      6     7
```

| Byte | Field   | Range          | Description                              |
|------|---------|----------------|------------------------------------------|
| 0    | START   | 0xA5           | sync                                     |
| 1    | VERSION | 0x01           | bump on breaking changes                 |
| 2    | TYPE    | enum           | see table below                          |
| 3    | CHANNEL | 1–16           | MIDI channel; high nibble reserved=0     |
| 4    | DATA1   | 0–127 / 0–87   | semantic per TYPE                        |
| 5    | DATA2   | 0–127 / 0–11   | semantic per TYPE                        |
| 6    | SEQ     | 0–255          | wrap-around sequence; diag only          |
| 7    | END     | 0xC3 ^ SEQ ^ T | XOR-check terminator                     |

## TYPE values

| Value | Name       | DATA1 meaning  | DATA2 meaning      |
|-------|------------|----------------|--------------------|
| 0x01  | NoteOn     | MIDI note 0–127| velocity 1–127     |
| 0x02  | NoteOff    | MIDI note 0–127| release velocity   |
| 0x03  | CC         | controller #   | value 0–127        |
| 0x04  | PitchBend  | LSB            | MSB                |
| 0x05  | Ping       | 0              | 0 (echoed back)    |
| 0xFE  | Color      | key index 0–87 | palette index 0–11 |
| 0xFF  | Error      | error code     | extra info         |

## Sender pseudocode (Unity side)

```csharp
static byte[] BuildFrame(byte type, byte channel, byte d1, byte d2, byte seq) {
    var buf = new byte[8];
    buf[0] = 0xA5;
    buf[1] = 0x01;
    buf[2] = type;
    buf[3] = (byte)(channel & 0x0F);
    buf[4] = d1;
    buf[5] = d2;
    buf[6] = seq;
    buf[7] = (byte)(0xC3 ^ seq ^ type);
    return buf;
}
```

## Receiver pseudocode (ESP32 side)

```cpp
enum class State { WaitStart, ReadBody };
State st = State::WaitStart;
uint8_t body[7]; uint8_t bodyIdx = 0;

void onByte(uint8_t b) {
    if (st == State::WaitStart) {
        if (b == 0xA5) { st = State::ReadBody; bodyIdx = 0; }
        return;
    }
    body[bodyIdx++] = b;
    if (bodyIdx < 7) return;
    st = State::WaitStart;

    uint8_t version = body[0];
    uint8_t type    = body[1];
    uint8_t channel = body[2] & 0x0F;
    uint8_t d1      = body[3];
    uint8_t d2      = body[4];
    uint8_t seq     = body[5];
    uint8_t end     = body[6];
    if (version != 0x01) return;
    if (end != (0xC3 ^ seq ^ type)) return;
    dispatch(type, channel, d1, d2, seq);
}
```

## Lost-frame policy

This is a performance protocol: lost frames are not retried. If three
consecutive sequence gaps are detected, the ESP32 sends `All Notes Off`
(CC#123) on every channel and logs the event.
