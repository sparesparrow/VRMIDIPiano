# Integration Test Plan

This is a pragmatic, by-hand test plan for the MVP. Run before any
public release of either the firmware or the APK.

## Equipment

- ESP32-S3 DevKitC-1, USB-C cable to host PC
- Quest 1 with developer mode on, paired to `VRPiano-Bridge`
- DAW that records MIDI: **Reaper**, **Ableton Live**, or
  `arecordmidi` on Linux
- (optional) WS2812B 88-LED strip, SSD1306 OLED, sustain pedal
- MIDI-OX (Windows) or `aseqdump` (Linux) for inspection

## Pre-flight

- [ ] `pio run` succeeds for `env:esp32-s3-devkitc-1` with no warnings
      higher than info.
- [ ] After flashing, serial monitor prints
      `[boot] ready as 'VRPiano-Bridge'`.
- [ ] DAW lists `VRPiano-Bridge` as both an input and output device.
- [ ] Unity Editor play-mode logs
      `[bt:editor] tx A5-01-01-...` when "trigger" is simulated.

## Functional tests

### T1 — Single note round-trip
**Steps:** Trigger key C4 (note 60) in the app.
**Pass:** DAW shows `NoteOn ch=1 note=60 vel∈[40..127]`, then
`NoteOff ch=1 note=60` on release.
**Fail conditions:** missing note, wrong channel, vel=0 on press.

### T2 — Velocity scaling
**Steps:** Trigger C4 with slow controller motion, then with sharp
flick. Repeat 5 times each.
**Pass:** Sharp-flick velocity > slow-motion velocity in every pair.
Velocity values cover at least the 40..120 range across trials.

### T3 — Polyphony / no dropped notes
**Steps:** Play a C-major chord (C4 E4 G4) by quickly aiming + pressing
both controllers; release both.
**Pass:** DAW shows all 3 NoteOn + all 3 NoteOff, in any order.

### T4 — Sustain pedal
**Steps:** Press and release the foot pedal while playing notes.
**Pass:** DAW sees `CC#64 val=127` on press, `val=0` on release. Notes
released during pedal-down sustain in the DAW.

### T5 — Disconnect safety
**Steps:** Hold C4, then power-off the ESP32.
**Pass:** Within 1 s, DAW receives `All Notes Off` (CC#123) on every
channel. No stuck notes.

### T6 — Color persistence
**Steps:** Paint key D3 magenta, exit app, relaunch.
**Pass:** D3 restored to magenta on next session. ESP32 LED strip
position #29 (`D3 = note 50, index 29`) also lights magenta.

### T7 — OLED status (optional)
**Steps:** Watch the OLED while connecting and disconnecting BT.
**Pass:** Top line reads `BT:ok USB:ok` when both up; flips to `BT:off`
within 2 s of disconnection.

### T8 — RTP-MIDI fallback (optional, when enabled)
**Steps:** Build firmware with `ENABLE_RTP_MIDI=true`. Use rtpMIDI
(Windows) or `applemidi-driver` (Linux) to connect.
**Pass:** Same as T1 but via Wi-Fi. Note: expected extra 5–15 ms jitter.

## Latency benchmark (T9)

Use the Ping packet to bound the firmware path:

1. From a desktop test rig, run `tests/ping_rtt.py` (TODO: provide one)
   that opens the same SPP socket and timestamps echo replies.
2. Sample 200 pings at 20 Hz. Record p50, p95, p99 into
   `tests/latency-benchmark.csv`.

Then the user-facing path:

1. In Reaper, route the MIDI track to a simple synth and arm the
   project.
2. Use the project clock to measure controller-press → audio-out using
   a phone slow-mo recording (240 fps) of the controller and the DAW
   meter. Aim for ≤ 50 ms.

## Stress test (T10)

Play continuously for 10 minutes with both controllers, trying to
overrun the parser. The pass criterion is:

- `framesRejected / framesAccepted < 0.1 %` per the OLED counters.
- DAW MIDI log has no `NoteOn` orphans (a `NoteOn` without a matching
  `NoteOff` within 5 s).

## Regression check after firmware bumps

- [ ] T1, T3, T5, T9 (the fast ones) — run before merging firmware PRs.
- [ ] Full T1–T10 before tagging a release.
