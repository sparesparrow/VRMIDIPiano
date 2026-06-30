#include <Arduino.h>

#ifndef USE_BT_SPP
#if CONFIG_IDF_TARGET_ESP32
#define USE_BT_SPP 1
#else
#define USE_BT_SPP 0
#endif
#endif

#ifndef USE_UDP_INPUT
#define USE_UDP_INPUT 1
#endif

#ifndef USE_USB_MIDI
#define USE_USB_MIDI 0
#endif

#ifndef MIDI_CHANNEL
#define MIDI_CHANNEL 1
#endif

#ifndef MIDI_TX_PIN
#define MIDI_TX_PIN 17
#endif

#ifndef UDP_LISTEN_PORT
#define UDP_LISTEN_PORT 5004
#endif

#ifndef USE_KEY_LEDS
#define USE_KEY_LEDS 1
#endif

#ifndef KEY_LED_PIN
#define KEY_LED_PIN 18
#endif

#ifndef KEY_LED_COUNT
#define KEY_LED_COUNT 88
#endif

#ifndef WIFI_AP_SSID
#define WIFI_AP_SSID "VRMIDI-ESP32"
#endif

#ifndef WIFI_AP_PASSWORD
#define WIFI_AP_PASSWORD "vrmidi123"
#endif

#ifndef WIFI_STA_SSID
#define WIFI_STA_SSID ""
#endif

#ifndef WIFI_STA_PASSWORD
#define WIFI_STA_PASSWORD ""
#endif

#if USE_BT_SPP
#include <BluetoothSerial.h>
BluetoothSerial SerialBT;
#endif

#if USE_UDP_INPUT
#include <WiFi.h>
#include <WiFiUdp.h>
WiFiUDP udp;
#endif

#if USE_USB_MIDI
#include <Adafruit_TinyUSB.h>
#include <MIDI.h>
Adafruit_USBD_MIDI usbMidiDevice;
MIDI_CREATE_INSTANCE(Adafruit_USBD_MIDI, usbMidiDevice, UsbMidi);
#endif

#if USE_KEY_LEDS
#include <Adafruit_NeoPixel.h>
Adafruit_NeoPixel keyLeds(KEY_LED_COUNT, KEY_LED_PIN, NEO_GRB + NEO_KHZ800);
#endif

namespace {
constexpr uint8_t kStartByte = 0xA5;
constexpr uint8_t kEndByte = 0x5A;
constexpr uint8_t kCommandNoteOff = 0x80;
constexpr uint8_t kCommandNoteOn = 0x90;
constexpr uint8_t kCommandControlChange = 0xB0;
constexpr uint8_t kCommandKeyColor = 0xC1;
constexpr uint8_t kFrameLength = 5;
constexpr uint8_t kLowestPianoNote = 21;
constexpr uint8_t kHighestPianoNote = 108;

struct BridgeFrame {
    uint8_t note;
    uint8_t value;
    uint8_t command;
};

class FrameParser {
public:
    bool push(uint8_t byteValue, BridgeFrame &frame) {
        if (index_ == 0 && byteValue != kStartByte) {
            return false;
        }

        buffer_[index_++] = byteValue;
        if (index_ < kFrameLength) {
            return false;
        }

        index_ = 0;
        if (buffer_[0] != kStartByte || buffer_[4] != kEndByte) {
            return false;
        }

        if (!isSupportedCommand(buffer_[3])) {
            return false;
        }

        frame.note = buffer_[1] & 0x7F;
        frame.value = buffer_[2] & 0x7F;
        frame.command = buffer_[3];
        return true;
    }

private:
    static bool isSupportedCommand(uint8_t command) {
        return command == kCommandNoteOn
            || command == kCommandNoteOff
            || command == kCommandControlChange
            || command == kCommandKeyColor;
    }

    uint8_t buffer_[kFrameLength] = {0};
    uint8_t index_ = 0;
};

FrameParser parser;
uint32_t framesReceived = 0;
uint32_t framesRejected = 0;
uint32_t lastStatusMs = 0;

#if USE_KEY_LEDS
void setKeyColor(uint8_t midiNote, uint8_t packedColor);
#endif

void sendRawMidi(uint8_t status, uint8_t data1, uint8_t data2) {
#if USE_USB_MIDI
    const uint8_t command = status & 0xF0;
    if (command == kCommandNoteOn) {
        UsbMidi.sendNoteOn(data1, data2, MIDI_CHANNEL);
    } else if (command == kCommandNoteOff) {
        UsbMidi.sendNoteOff(data1, data2, MIDI_CHANNEL);
    } else if (command == kCommandControlChange) {
        UsbMidi.sendControlChange(data1, data2, MIDI_CHANNEL);
    }
#else
    Serial1.write(status);
    Serial1.write(data1 & 0x7F);
    Serial1.write(data2 & 0x7F);
#endif
}

void handleFrame(const BridgeFrame &frame) {
    uint8_t command = frame.command;
    uint8_t value = frame.value;

    if (command == kCommandKeyColor) {
#if USE_KEY_LEDS
        setKeyColor(frame.note, value);
#endif
        framesReceived++;
        return;
    }

    if (command == kCommandNoteOn && value == 0) {
        command = kCommandNoteOff;
    }

    sendRawMidi(command | ((MIDI_CHANNEL - 1) & 0x0F), frame.note, value);
    framesReceived++;
}

#if USE_KEY_LEDS
uint8_t scale3Bit(uint8_t value) {
    return static_cast<uint8_t>((static_cast<uint16_t>(value & 0x07) * 255U) / 7U);
}

void unpackRgb332(uint8_t packed, uint8_t &red, uint8_t &green, uint8_t &blue) {
    red = scale3Bit((packed >> 4) & 0x07);
    green = scale3Bit((packed >> 1) & 0x07);
    blue = (packed & 0x01) ? 255 : 0;
}

void setKeyColor(uint8_t midiNote, uint8_t packedColor) {
    if (midiNote < kLowestPianoNote || midiNote > kHighestPianoNote) {
        return;
    }

    const uint16_t ledIndex = static_cast<uint16_t>(midiNote - kLowestPianoNote);
    if (ledIndex >= KEY_LED_COUNT) {
        return;
    }

    uint8_t red;
    uint8_t green;
    uint8_t blue;
    unpackRgb332(packedColor, red, green, blue);
    keyLeds.setPixelColor(ledIndex, keyLeds.Color(red, green, blue));
    keyLeds.show();
}
#endif

void feedBytes(Stream &stream) {
    while (stream.available() > 0) {
        BridgeFrame frame;
        if (parser.push(static_cast<uint8_t>(stream.read()), frame)) {
            handleFrame(frame);
        }
    }
}

#if USE_UDP_INPUT
void setupWiFi() {
    const bool hasStaCredentials = strlen(WIFI_STA_SSID) > 0;
    if (hasStaCredentials) {
        WiFi.mode(WIFI_STA);
        WiFi.begin(WIFI_STA_SSID, WIFI_STA_PASSWORD);
        const uint32_t startMs = millis();
        while (WiFi.status() != WL_CONNECTED && millis() - startMs < 7000) {
            delay(50);
        }
    }

    if (WiFi.status() != WL_CONNECTED) {
        WiFi.mode(WIFI_AP);
        WiFi.softAP(WIFI_AP_SSID, WIFI_AP_PASSWORD);
        Serial.print("UDP MIDI AP started at ");
        Serial.println(WiFi.softAPIP());
    } else {
        Serial.print("UDP MIDI STA connected at ");
        Serial.println(WiFi.localIP());
    }

    udp.begin(UDP_LISTEN_PORT);
    Serial.print("UDP MIDI listening on port ");
    Serial.println(UDP_LISTEN_PORT);
}

void pollUdp() {
    int packetSize = udp.parsePacket();
    while (packetSize > 0) {
        while (packetSize-- > 0) {
            int value = udp.read();
            if (value < 0) {
                break;
            }

            BridgeFrame frame;
            if (parser.push(static_cast<uint8_t>(value), frame)) {
                handleFrame(frame);
            }
        }
        packetSize = udp.parsePacket();
    }
}
#endif

void printStatus() {
    if (millis() - lastStatusMs < 5000) {
        return;
    }

    lastStatusMs = millis();
    Serial.print("VRMIDI frames=");
    Serial.print(framesReceived);
    Serial.print(" rejected=");
    Serial.print(framesRejected);
#if USE_BT_SPP
    Serial.print(" bt_clients=");
    Serial.print(SerialBT.hasClient() ? 1 : 0);
#endif
    Serial.println();
}
}  // namespace

void setup() {
    Serial.begin(115200);
    delay(250);
    Serial.println("VR MIDI Piano bridge starting");

#if USE_USB_MIDI
    if (!TinyUSBDevice.isInitialized()) {
        TinyUSBDevice.begin(0);
    }
    UsbMidi.begin(MIDI_CHANNEL_OMNI);
    if (TinyUSBDevice.mounted()) {
        TinyUSBDevice.detach();
        delay(10);
        TinyUSBDevice.attach();
    }
    Serial.println("USB MIDI output enabled");
#else
    Serial1.begin(31250, SERIAL_8N1, -1, MIDI_TX_PIN);
    Serial.print("DIN/serial MIDI output enabled on TX pin ");
    Serial.println(MIDI_TX_PIN);
#endif

#if USE_KEY_LEDS
    keyLeds.begin();
    keyLeds.clear();
    keyLeds.show();
    Serial.print("Key LED output enabled on pin ");
    Serial.print(KEY_LED_PIN);
    Serial.print(" count=");
    Serial.println(KEY_LED_COUNT);
#endif

#if USE_BT_SPP
    if (!SerialBT.begin("VRMIDI-ESP32")) {
        Serial.println("Bluetooth SPP start failed");
    } else {
        Serial.println("Bluetooth SPP device name: VRMIDI-ESP32");
    }
#else
    Serial.println("Bluetooth SPP disabled for this build target");
#endif

#if USE_UDP_INPUT
    setupWiFi();
#endif
}

void loop() {
#if USE_BT_SPP
    feedBytes(SerialBT);
#endif

#if USE_UDP_INPUT
    pollUdp();
#endif

#if USE_USB_MIDI
    UsbMidi.read();
#endif

    printStatus();
}