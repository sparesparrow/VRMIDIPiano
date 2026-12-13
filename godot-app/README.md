# VR MIDI Piano: Godot / OpenXR build (PICO 4 Ultra + Meta Quest)

Godot 4.6 port of the Unity headset app. One project, two export presets. The ESP32-S3
firmware and the 5-byte protocol are unchanged, so the existing bridge works as is.

## What it does

- 88-key A0–C8 keyboard played with laser pointers from **both** controllers (trigger, with
  press/release hysteresis 0.65 / 0.35 and haptics).
- Built-in electric-piano synth, so it makes sound without the ESP32 or a DAW.
- UDP `0xA5 note vel cmd 0x5A` frames to `192.168.4.1:5004` (NOTE_ON/OFF, CC, KEY_COLOR RGB332).
- Colour mode: pick a swatch, point at keys; colours persist and are sent as KEY_COLOR for the
  WS2812 strip.
- Looper: 4 bars, 1/16 quantize, overdub, BPM 60–180, CSV trace in `user://loop_trace.csv`.
- Resonant visualizer: cymatics rings per note, coloured by pitch.
- Shortcuts: A/X toggles colour mode, B/Y toggles loop record, left menu button toggles loop play.

## Change the ESP32 address without rebuilding

```ini
; /sdcard/Android/data/com.sparesparrow.vrmidipiano/files/settings.cfg
[midi]
target_ip="192.168.4.1"
target_port=5004
```

## Build (headless)

```bash
export ANDROID_HOME=~/Android/sdk   # build-tools 35.0.1, platforms;android-35, ndk 28.1
godot --headless --path godot-app --export-release "PICO 4 Ultra" ../builds/VRMIDIPiano-pico.apk
godot --headless --path godot-app --export-release "Meta Quest"  ../builds/VRMIDIPiano-quest.apk
```

The build template under `android/build` comes from Godot's `android_source.zip`
(Project → Install Android Build Template). The OpenXR vendors plugin is
`addons/godotopenxrvendors` v5.2.1. Release keystore via `GODOT_ANDROID_KEYSTORE_RELEASE_*`.

## Tests

```bash
godot --headless --path godot-app -s tests/test_protocol.gd   # frame parity with the Python reference
godot --headless --path godot-app -s tests/smoke.gd           # scene, notes, loop, UDP loopback
```
