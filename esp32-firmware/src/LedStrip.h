// LedStrip.h — WS2812B feedback for the 88 piano keys.
#pragma once

#include <Arduino.h>

namespace vrpiano {

class LedStrip {
public:
    void begin();
    // keyIndex 0..87, palette 0..11 (matches Unity ColorPicker swatches).
    void setKeyColor(uint8_t keyIndex, uint8_t paletteIndex);
    // Flash a key for a note-on event; auto-decays on update().
    void flashKey(uint8_t keyIndex, uint8_t velocity);
    void update();
    void clear();
};

}  // namespace vrpiano
