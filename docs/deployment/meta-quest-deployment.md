# Meta Quest Deployment Guide

## 1. Unity project setup

Use Unity 2021.3 LTS with Android Build Support.

Recommended Player settings:

| Setting | Value |
|---|---|
| Platform | Android |
| Scripting backend | IL2CPP |
| Target architectures | ARM64 |
| Minimum API | Android 6.0+ |
| Target API | Android 10/API 29 for Quest 1 compatibility |
| Graphics API | OpenGLES3 or Vulkan after device validation |
| XR provider | Oculus / Meta XR |

Scene checklist:

1. Add an XR/OVR camera rig.
2. Add a controller child transform as the `VRPianoController.rayOrigin`.
3. Add a `LineRenderer` for the pointer.
4. Create white and black key prefabs with colliders and `PianoKey`.
5. Use `PianoKeyboardBuilder.BuildKeyboard()` to generate A0-C8.
6. Add either `BluetoothMIDI` or `UdpMIDI` and wire it to `VRPianoController`.

The Unity package manifest is included under `unity-app/Packages/manifest.json` for Unity 2021.3 LTS.

## 2. ESP32-S3 production path: UDP to USB MIDI

Use this path for Quest 1 + ESP32-S3 native USB MIDI.

1. Build firmware with the `esp32s3_udp_usb_midi` PlatformIO environment.
2. Flash the ESP32-S3.
3. Connect ESP32-S3 USB to the DAW PC. It should enumerate as a USB MIDI device.
4. Connect Quest Wi-Fi to the ESP32 access point:
   - SSID: `VRMIDI-ESP32`
   - Password: `vrmidi123`
5. In Unity, set `VRPianoController.transportMode = Udp` and `UdpMIDI.targetIp = 192.168.4.1`.
6. Build and deploy the APK to Quest.

## 3. Bluetooth SPP validation path

Use this only with a classic ESP32 board because ESP32-S3 has no Bluetooth Classic radio.

1. Build firmware with the `esp32_classic_spp_din_midi` PlatformIO environment.
2. Pair Quest with the bonded Bluetooth device named `VRMIDI-ESP32`.
3. In Unity, set `VRPianoController.transportMode = Bluetooth`.
4. Set `BluetoothMIDI.targetDevice` to either `VRMIDI-ESP32` or the module MAC address.
5. Route DIN/serial MIDI into the DAW.

## 4. ADB deploy smoke test

Suggested local commands:

```powershell
adb devices
adb install -r .\Builds\VRMIDIPiano.apk
adb logcat -s Unity VRMIDI-BluetoothConnect
```

Or use the helper script:

```powershell
.\scripts\deploy-quest.ps1 -ApkPath .\unity-app\Builds\VRMIDIPiano.apk
```

Pass `-ApplicationId` if Unity Player Settings use a custom Android package name.

Pass criteria:

- App starts at stable Quest frame rate.
- Pointer ray highlights keys.
- Trigger press sends `NOTE_ON`; release sends `NOTE_OFF`.
- DAW receives notes 21-108 with velocity 1-127.
- End-to-end latency is under 50 ms for normal play.