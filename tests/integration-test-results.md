# Integration Test Results

## Static validation completed

| Area | Result | Notes |
|---|---|---|
| Binary protocol | Prepared | Python reference tests cover encoding, clamping, parser recovery, and command rejection. |
| Unity interaction | Prepared | Scripts implement raycast selection, trigger hysteresis, note on/off, color assignment, BT and UDP transports. |
| Android bridge | Prepared | Bonded-device SPP bridge implemented with insecure RFCOMM and secure fallback. |
| ESP32 firmware | Prepared | Shared parser, BT SPP conditional path, UDP input, USB MIDI, and serial/DIN fallback implemented. |
| Quest deployment | Prepared | Deployment guide documents APK and headset setup. |
| Shared bridge | Passed static/protocol tests | Python protocol tests pass and packet replay CLI starts successfully. |
| LED sync | Prepared | `KEY_COLOR` frames map MIDI notes 21-108 to WS2812/NeoPixel LEDs 0-87. |
| Resonant visuals | Prepared | Unity `ResonantPianoVisualizer` can be wired to `VRPianoController.OnNoteOn`. |

## Hardware tests pending

Hardware execution is required for final pass/fail:

1. Pair/connect Quest to the selected transport.
2. Monitor ESP32 serial logs for received frame count.
3. Monitor DAW MIDI input for note correctness.
4. Run latency benchmark and fill `latency-benchmark.csv`.
5. Run 10-minute rapid-note stress test.