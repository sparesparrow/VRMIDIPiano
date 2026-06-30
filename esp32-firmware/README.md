# ESP32 Firmware

## PlatformIO configuration

This repository currently has an accidental `platformio.ini` directory. PlatformIO expects a file with that name.

To repair it on Windows:

```powershell
.\setup-platformio.ps1 -Force
```

Or build directly from the example config without renaming:

```powershell
pio run -d . -c platformio.example.ini -e esp32s3_udp_usb_midi
pio run -d . -c platformio.example.ini -e esp32_classic_spp_din_midi
```

## Hardware targets

- `esp32s3_udp_usb_midi`: ESP32-S3, Quest UDP input, native USB MIDI output.
- `esp32_classic_spp_din_midi`: classic ESP32, Quest Bluetooth SPP input, DIN/serial MIDI output.

ESP32-S3 does not support Bluetooth Classic SPP, so use UDP for the ESP32-S3 deployment path.

## LED sync

The firmware accepts `KEY_COLOR` frames (`0xC1`) from Unity color-assignment mode and maps MIDI notes 21-108 to WS2812/NeoPixel indices 0-87. Defaults:

- `KEY_LED_PIN=18`
- `KEY_LED_COUNT=88`
- color payload: 7-bit-safe RGB332