# CI/CD and Release Checklist

## Pre-merge checks

Run these before packaging a Quest build:

```powershell
python -m pytest tests
.\scripts\build-firmware.ps1 -Environment esp32s3_udp_usb_midi
.\scripts\build-firmware.ps1 -Environment esp32_classic_spp_din_midi
```

Unity validation requires an installed Unity editor or GameCI runner:

```powershell
Unity.exe -batchmode -projectPath unity-app -quit -nographics -executeMethod UnityEditor.SyncVS.SyncSolution
```

## Release gate

- Protocol tests pass.
- Firmware builds for the selected hardware path.
- APK installs on Quest with `adb install -r`.
- MIDI monitor shows matching note on/off pairs.
- 10-minute stress test has no stuck notes and no dropped note-off events.
- Latency benchmark p95 is below 50 ms.

## Rollback

Keep the previous APK and firmware binary together as a release pair. If a deployment fails:

1. Reinstall the previous APK with `adb install -r`.
2. Reflash the previous ESP32 firmware image.
3. Re-run the MIDI monitor smoke test before returning the headset to use.