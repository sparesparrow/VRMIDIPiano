#include "MidiOut.h"

#include <MIDI.h>

#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
  #include <Adafruit_TinyUSB.h>
  Adafruit_USBD_MIDI usb_midi;
  MIDI_CREATE_INSTANCE(Adafruit_USBD_MIDI, usb_midi, MIDI_USB);
#endif

namespace vrpiano {

static inline uint8_t clamp_ch(uint8_t ch) {
    return (ch < 1) ? 1 : (ch > 16 ? 16 : ch);
}

void MidiOut::begin() {
#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
    usb_midi.setStringDescriptor(cfg::USB_MIDI_NAME);
    MIDI_USB.begin(MIDI_CHANNEL_OMNI);
    TinyUSBDevice.begin(0);
#endif
}

void MidiOut::noteOn(uint8_t channel, uint8_t note, uint8_t vel) {
    channel = clamp_ch(channel);
    if (note > 127) return;
    if (vel == 0) { noteOff(channel, note, 0); return; }
    if (vel > 127) vel = 127;
#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
    MIDI_USB.sendNoteOn(note, vel, channel);
#else
    (void)note; (void)vel; (void)channel;
#endif
}

void MidiOut::noteOff(uint8_t channel, uint8_t note, uint8_t vel) {
    channel = clamp_ch(channel);
    if (note > 127) return;
    if (vel > 127) vel = 127;
#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
    MIDI_USB.sendNoteOff(note, vel, channel);
#else
    (void)note; (void)vel; (void)channel;
#endif
}

void MidiOut::controlChange(uint8_t channel, uint8_t cc, uint8_t value) {
    channel = clamp_ch(channel);
    if (cc > 127 || value > 127) return;
#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
    MIDI_USB.sendControlChange(cc, value, channel);
#else
    (void)cc; (void)value; (void)channel;
#endif
}

void MidiOut::pitchBend(uint8_t channel, uint8_t lsb, uint8_t msb) {
    channel = clamp_ch(channel);
#if defined(USE_TINYUSB) && !defined(VRPIANO_NO_USB_MIDI)
    int16_t bend = ((int16_t)(msb & 0x7F) << 7) | (lsb & 0x7F);
    bend -= 0x2000;  // center to ±0x2000
    MIDI_USB.sendPitchBend(bend, channel);
#else
    (void)lsb; (void)msb; (void)channel;
#endif
}

void MidiOut::allNotesOff() {
    for (uint8_t ch = 1; ch <= 16; ++ch) controlChange(ch, 123, 0);
}

}  // namespace vrpiano
