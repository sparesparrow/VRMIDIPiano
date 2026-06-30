# Review Checklist

## Implementation review

- [x] Fixed protocol contract around a deterministic 5-byte frame.
- [x] Added Unity Quest raycast interaction with trigger hysteresis.
- [x] Added key visual state without mutating shared materials.
- [x] Added Android Bluetooth SPP bridge for bonded devices.
- [x] Added UDP transport for ESP32-S3 deployment.
- [x] Added ESP32 parser shared by BT and UDP inputs.
- [x] Added USB MIDI output path for ESP32-S3 and serial/DIN fallback for classic ESP32.
- [x] Added Python protocol reference tests.

## Known deployment caveat

The current repository contains `esp32-firmware/platformio.ini` as a directory. PlatformIO expects this path to be a file. The implementation includes `esp32-firmware/platformio.example.ini`; rename it to `platformio.ini` after removing the incorrect directory.

## Hardware validation still required

- [ ] Confirm ESP32-S3 enumerates as USB MIDI on the target DAW PC.
- [ ] Confirm Quest can sustain UDP packets to the ESP32 AP without Wi-Fi power-save jitter.
- [ ] Confirm Bluetooth SPP path on a classic ESP32 if that path remains in scope.
- [ ] Run the 10-minute no-stuck-notes stress test.