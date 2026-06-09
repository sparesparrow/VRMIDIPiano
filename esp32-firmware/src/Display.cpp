#include "Display.h"

#include <Adafruit_GFX.h>
#include <Adafruit_SSD1306.h>
#include <Wire.h>

#include "Config.h"

namespace vrpiano {

namespace {

Adafruit_SSD1306 g_oled(cfg::OLED_W, cfg::OLED_H, &Wire, -1);

const char* kNoteNames[12] = {
    "C", "C#", "D", "D#", "E", "F",
    "F#", "G", "G#", "A", "A#", "B"
};

void drawNoteName(uint8_t note, char* out, size_t n) {
    if (note > 127) { snprintf(out, n, "--"); return; }
    int octave = (int)(note / 12) - 1;
    snprintf(out, n, "%s%d", kNoteNames[note % 12], octave);
}

}  // namespace

bool Display::begin() {
    Wire.begin(cfg::PIN_I2C_SDA, cfg::PIN_I2C_SCL);
    ok_ = g_oled.begin(SSD1306_SWITCHCAPVCC, cfg::OLED_I2C_ADDR);
    if (!ok_) return false;
    g_oled.clearDisplay();
    g_oled.setTextSize(1);
    g_oled.setTextColor(SSD1306_WHITE);
    g_oled.setCursor(0, 0);
    g_oled.println(F("VRPiano-Bridge"));
    g_oled.println(F("booting..."));
    g_oled.display();
    return true;
}

void Display::render(const DisplayState& s) {
    if (!ok_) return;
    const uint32_t now = millis();
    if (now - lastRender_ < 100) return;   // 10 fps cap
    lastRender_ = now;

    g_oled.clearDisplay();
    g_oled.setCursor(0, 0);
    g_oled.printf("BT:%s  USB:%s\n",
                  s.btConnected  ? "ok " : "off",
                  s.usbConnected ? "ok " : "off");
    char note[6];
    drawNoteName(s.lastNote, note, sizeof(note));
    g_oled.printf("Note:%-4s v:%3u\n", note, s.lastVel);
    g_oled.printf("ok:%lu err:%lu\n",
                  (unsigned long)s.framesAccepted,
                  (unsigned long)s.framesRejected);
    g_oled.display();
}

}  // namespace vrpiano
