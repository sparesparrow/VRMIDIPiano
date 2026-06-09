# MIDI Mapping

## Notes

88-key piano, MIDI 21..108.

| Octave | Notes (MIDI #) | Note names                     |
|-------:|----------------|--------------------------------|
|     -1 | 21..23         | A0, A#0, B0                    |
|      0 | 24..35         | C1..B1                         |
|      1 | 36..47         | C2..B2                         |
|      2 | 48..59         | C3..B3                         |
|      3 | 60..71         | C4 (Middle C) ..B4             |
|      4 | 72..83         | C5..B5                         |
|      5 | 84..95         | C6..B6                         |
|      6 | 96..107        | C7..B7                         |
|      7 | 108            | C8                             |

Helpers:

```
note      = 21 + keyIndex                  // keyIndex ∈ [0..87]
octave    = (note / 12) - 1
keyClass  = note % 12                      // 0=C, 1=C#, …, 11=B
isBlack   = {1, 3, 6, 8, 10}.Contains(keyClass)
```

## Velocity

Derived from controller angular velocity at note-on:

```
v = clamp(round(64 + 63 * tanh(|ω| / 4)), 1, 127)
```

Calibration constants live in `VRPianoController.VelocityCurve`.

## Control Change

| CC #  | Name           | Source                              |
|------:|----------------|-------------------------------------|
| 64    | Sustain        | ESP32 GPIO 4 pedal, debounced       |
| 1     | Mod wheel      | Quest left thumbstick Y (optional)  |
| 11    | Expression     | Quest right grip strength (optional)|
| 123   | All Notes Off  | sent on BT disconnect / panic       |

## Channels

- Channel 1: default piano output.
- Channels 2–16: reserved for split keyboard / multi-controller setups.
