#include "LedStrip.h"

#include <FastLED.h>
#include "Config.h"

namespace vrpiano {

namespace {

CRGB g_leds[cfg::LED_COUNT];
uint8_t g_baseHue[cfg::LED_COUNT] = {0};
uint8_t g_baseSat[cfg::LED_COUNT] = {0};
uint8_t g_baseVal[cfg::LED_COUNT] = {0};
uint8_t g_flashVal[cfg::LED_COUNT] = {0};

// 12 swatches matching Unity's ColorPicker; HSV for warm interpolation.
constexpr CHSV kPalette[12] = {
    CHSV(  0, 255, 255),  // 0 red
    CHSV( 22, 255, 255),  // 1 orange
    CHSV( 45, 255, 255),  // 2 yellow
    CHSV( 75, 255, 255),  // 3 lime
    CHSV(105, 255, 255),  // 4 green
    CHSV(140, 255, 255),  // 5 teal
    CHSV(160, 255, 255),  // 6 cyan
    CHSV(175, 255, 255),  // 7 azure
    CHSV(190, 255, 255),  // 8 blue
    CHSV(210, 255, 255),  // 9 violet
    CHSV(230, 255, 255),  // 10 magenta
    CHSV(  0,   0, 255),  // 11 white
};

}  // namespace

void LedStrip::begin() {
    FastLED.addLeds<WS2812B, cfg::PIN_LED_STRIP, GRB>(g_leds, cfg::LED_COUNT);
    FastLED.setBrightness(cfg::LED_BRIGHTNESS);
    clear();
}

void LedStrip::setKeyColor(uint8_t keyIndex, uint8_t paletteIndex) {
    if (keyIndex >= cfg::LED_COUNT) return;
    if (paletteIndex >= 12) paletteIndex = 11;
    g_baseHue[keyIndex] = kPalette[paletteIndex].h;
    g_baseSat[keyIndex] = kPalette[paletteIndex].s;
    g_baseVal[keyIndex] = kPalette[paletteIndex].v / 4;  // dim resting glow
}

void LedStrip::flashKey(uint8_t keyIndex, uint8_t velocity) {
    if (keyIndex >= cfg::LED_COUNT) return;
    g_flashVal[keyIndex] = velocity * 2;  // 0..254
}

void LedStrip::update() {
    for (int i = 0; i < cfg::LED_COUNT; ++i) {
        uint8_t v = qadd8(g_baseVal[i], g_flashVal[i]);
        g_leds[i] = CHSV(g_baseHue[i], g_baseSat[i], v);
        // Exponential decay of the flash overlay.
        g_flashVal[i] = scale8(g_flashVal[i], 220);
    }
    FastLED.show();
}

void LedStrip::clear() {
    for (int i = 0; i < cfg::LED_COUNT; ++i) {
        g_leds[i] = CRGB::Black;
        g_baseVal[i] = 0;
        g_flashVal[i] = 0;
    }
    FastLED.show();
}

}  // namespace vrpiano
