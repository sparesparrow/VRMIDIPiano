// Display.h — tiny status HUD on a 128×32 SSD1306.
#pragma once

#include <Arduino.h>

namespace vrpiano {

struct DisplayState {
    bool btConnected   = false;
    bool usbConnected  = false;
    uint8_t lastNote   = 0;     // MIDI note 0..127
    uint8_t lastVel    = 0;     // 0..127
    uint32_t framesAccepted = 0;
    uint32_t framesRejected = 0;
};

class Display {
public:
    bool begin();
    void render(const DisplayState& s);
private:
    bool ok_ = false;
    uint32_t lastRender_ = 0;
};

}  // namespace vrpiano
