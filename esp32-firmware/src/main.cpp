// VR MIDI Piano bridge — ESP32-S3 firmware.
//
// Pipeline: Bluetooth Classic SPP RX -> FrameParser -> MidiOut (USB MIDI)
// Side channels: WS2812B LED strip mirrors note flashes and colors;
// SSD1306 OLED shows status; sustain pedal on PIN_SUSTAIN_PED emits CC#64.
//
// All long-running work happens in loop(); BluetoothSerial is already
// backed by a FreeRTOS task internally.

#include <Arduino.h>
#include <BluetoothSerial.h>

#include "Config.h"
#include "Display.h"
#include "LedStrip.h"
#include "MidiOut.h"
#include "Protocol.h"

#if !defined(CONFIG_BT_ENABLED) || !defined(CONFIG_BLUEDROID_ENABLED)
#error "Bluetooth is not enabled in this build. Enable Classic Bluetooth in menuconfig."
#endif

using namespace vrpiano;

namespace {

BluetoothSerial g_bt;
MidiOut         g_midi;
LedStrip        g_leds;
Display         g_oled;
DisplayState    g_uiState;

// --- Sustain pedal state ---
bool     g_pedalState     = false;   // logical (true = pressed)
uint32_t g_pedalEdgeMs    = 0;
int      g_lastPedalRead  = HIGH;    // active-low

// --- BT connection state ---
volatile bool g_btConnected = false;

void onPacket(const Packet& p) {
    switch (p.type) {
    case PacketType::NoteOn:
        g_midi.noteOn(p.channel, p.data1, p.data2);
        if (p.data1 >= 21 && p.data1 <= 108) {
            g_leds.flashKey(p.data1 - 21, p.data2);
        }
        g_uiState.lastNote = p.data1;
        g_uiState.lastVel  = p.data2;
        break;
    case PacketType::NoteOff:
        g_midi.noteOff(p.channel, p.data1, p.data2);
        break;
    case PacketType::CC:
        g_midi.controlChange(p.channel, p.data1, p.data2);
        break;
    case PacketType::PitchBend:
        g_midi.pitchBend(p.channel, p.data1, p.data2);
        break;
    case PacketType::Color:
        if (p.data1 < 88) g_leds.setKeyColor(p.data1, p.data2);
        break;
    case PacketType::Ping: {
        // Echo back so Unity can measure RTT.
        uint8_t out[8] = { START_BYTE, PROTO_VER, (uint8_t)PacketType::Ping,
                           p.channel, p.data1, p.data2, p.seq,
                           (uint8_t)(END_BASE ^ p.seq ^ (uint8_t)PacketType::Ping) };
        g_bt.write(out, sizeof(out));
        break;
    }
    case PacketType::Error:
        // Logged via UART; nothing to forward.
        Serial.printf("[err] code=%u info=%u\n", p.data1, p.data2);
        break;
    }
}

FrameParser g_parser(&onPacket);

void onBtEvent(esp_spp_cb_event_t event, esp_spp_cb_param_t* /*param*/) {
    switch (event) {
    case ESP_SPP_SRV_OPEN_EVT:
        g_btConnected = true;
        Serial.println("[bt] client connected");
        break;
    case ESP_SPP_CLOSE_EVT:
        g_btConnected = false;
        Serial.println("[bt] client disconnected");
        g_midi.allNotesOff();
        break;
    default:
        break;
    }
}

void pollPedal() {
    int v = digitalRead(cfg::PIN_SUSTAIN_PED);
    if (v == g_lastPedalRead) return;
    if (millis() - g_pedalEdgeMs < cfg::PEDAL_DEBOUNCE_MS) return;
    g_lastPedalRead = v;
    g_pedalEdgeMs = millis();
    bool pressed = (v == LOW);    // active-low
    if (pressed == g_pedalState) return;
    g_pedalState = pressed;
    g_midi.controlChange(cfg::DEFAULT_CHANNEL, 64, pressed ? 127 : 0);
}

}  // namespace

void setup() {
    Serial.begin(115200);
    delay(50);
    Serial.println();
    Serial.println("[boot] VRPiano-Bridge starting");

    pinMode(cfg::PIN_SUSTAIN_PED, INPUT_PULLUP);

    if (cfg::ENABLE_LED_STRIP) g_leds.begin();
    if (cfg::ENABLE_OLED)      g_oled.begin();

    g_midi.begin();

    g_bt.register_callback(onBtEvent);
    if (!g_bt.begin(cfg::BT_DEVICE_NAME)) {
        Serial.println("[bt] FAILED to start; rebooting in 3s");
        delay(3000);
        ESP.restart();
    }
    g_bt.setTimeout(20);

    Serial.printf("[boot] ready as '%s' — waiting for SPP client\n",
                  cfg::BT_DEVICE_NAME);
}

void loop() {
    // Drain BT bytes -> parser. The parser invokes onPacket synchronously.
    while (g_bt.available() > 0) {
        uint8_t b = static_cast<uint8_t>(g_bt.read());
        g_parser.feed(b);
    }

    pollPedal();

    // Periodic status refresh.
    static uint32_t lastTick = 0;
    const uint32_t now = millis();
    if (now - lastTick >= 33) {           // ~30 fps
        lastTick = now;
        if (cfg::ENABLE_LED_STRIP) g_leds.update();
        if (cfg::ENABLE_OLED) {
            g_uiState.btConnected     = g_btConnected;
            g_uiState.usbConnected    =
#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
                TinyUSBDevice.mounted();
#else
                false;
#endif
            g_uiState.framesAccepted = g_parser.framesAccepted();
            g_uiState.framesRejected = g_parser.framesRejected();
            g_oled.render(g_uiState);
        }
    }

    // Cooperative yield so the BT task can run.
    delay(0);
}
