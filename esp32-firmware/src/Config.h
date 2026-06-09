// Config.h — compile-time pin map and feature toggles.
//
// Adjust for your wiring; defaults match an ESP32-S3-DevKitC-1.
#pragma once

namespace vrpiano::cfg {

// --- Identity ---
constexpr const char* BT_DEVICE_NAME = "VRPiano-Bridge";
constexpr const char* USB_MIDI_NAME  = "VRPiano-Bridge";

// --- MIDI ---
constexpr uint8_t DEFAULT_CHANNEL = 1;  // 1..16

// --- Pins ---
constexpr int PIN_LED_STRIP   = 8;    // WS2812B DIN
constexpr int PIN_SUSTAIN_PED = 4;    // active-low, internal pull-up
constexpr int PIN_STATUS_LED  = 48;   // onboard RGB on most S3 devkits
constexpr int PIN_I2C_SDA     = 17;   // OLED
constexpr int PIN_I2C_SCL     = 18;   // OLED

// --- LED strip ---
constexpr int LED_COUNT       = 88;
constexpr int LED_BRIGHTNESS  = 40;   // 0-255, keep modest to limit current

// --- OLED ---
constexpr int OLED_W = 128;
constexpr int OLED_H = 32;
constexpr uint8_t OLED_I2C_ADDR = 0x3C;

// --- Debounce ---
constexpr uint32_t PEDAL_DEBOUNCE_MS = 5;

// --- Feature toggles ---
constexpr bool ENABLE_OLED      = true;
constexpr bool ENABLE_LED_STRIP = true;
constexpr bool ENABLE_RTP_MIDI  = false;   // requires Wi-Fi creds in Config.cpp
constexpr bool ENABLE_USB_MIDI  =
#ifdef VRPIANO_NO_USB_MIDI
    false;
#else
    true;
#endif

}  // namespace vrpiano::cfg
