// MidiOut.h — thin abstraction over the available MIDI transports.
//
// On ESP32-S3 with VRPIANO_NO_USB_MIDI undefined we use TinyUSB's MIDI
// class to enumerate as a class-compliant USB MIDI device. Otherwise we
// fall back to RTP-MIDI (if enabled) and the Serial1 hardware UART.
#pragma once

#include <Arduino.h>
#include "Config.h"

#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
  #include <Adafruit_TinyUSB.h>
  extern Adafruit_USBD_MIDI usb_midi;
#endif

namespace vrpiano {

class MidiOut {
public:
    void begin();

    void noteOn(uint8_t channel1based, uint8_t note, uint8_t vel);
    void noteOff(uint8_t channel1based, uint8_t note, uint8_t vel);
    void controlChange(uint8_t channel1based, uint8_t cc, uint8_t value);
    void pitchBend(uint8_t channel1based, uint8_t lsb, uint8_t msb);

    // Panic: All Notes Off on every channel.
    void allNotesOff();
};

}  // namespace vrpiano
