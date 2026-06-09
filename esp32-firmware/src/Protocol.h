// Protocol.h — wire-format constants & decoder for the Quest⇄ESP32 link.
//
// Frame layout (8 bytes, little-endian):
//   [START=0xA5][VERSION][TYPE][CHANNEL][DATA1][DATA2][SEQ][END]
// END byte == (0xC3 ^ SEQ ^ TYPE), serving as a 1-byte XOR check.
//
// The parser is byte-oriented so it can be driven directly from a
// BluetoothSerial::read() loop. It resyncs automatically on the next
// 0xA5 after any corruption.
#pragma once

#include <Arduino.h>

namespace vrpiano {

static constexpr uint8_t START_BYTE   = 0xA5;
static constexpr uint8_t PROTO_VER    = 0x01;
static constexpr uint8_t END_BASE     = 0xC3;
static constexpr size_t  FRAME_BYTES  = 8;

enum class PacketType : uint8_t {
    NoteOn    = 0x01,
    NoteOff   = 0x02,
    CC        = 0x03,
    PitchBend = 0x04,
    Ping      = 0x05,
    Color     = 0xFE,
    Error     = 0xFF,
};

struct Packet {
    PacketType type;
    uint8_t channel;   // 1..16
    uint8_t data1;
    uint8_t data2;
    uint8_t seq;
};

// FrameParser feeds bytes in, emits decoded Packets via a callback.
class FrameParser {
public:
    using Handler = void (*)(const Packet&);

    explicit FrameParser(Handler h) : handler_(h) {}

    void feed(uint8_t b) {
        switch (state_) {
        case State::WaitStart:
            if (b == START_BYTE) {
                state_ = State::ReadBody;
                idx_ = 0;
            }
            break;

        case State::ReadBody:
            body_[idx_++] = b;
            if (idx_ < FRAME_BYTES - 1) return;
            state_ = State::WaitStart;
            decode_();
            break;
        }
    }

    uint32_t framesAccepted() const { return accepted_; }
    uint32_t framesRejected() const { return rejected_; }

private:
    enum class State { WaitStart, ReadBody };

    void decode_() {
        const uint8_t version = body_[0];
        const uint8_t type    = body_[1];
        const uint8_t channel = body_[2] & 0x0F;
        const uint8_t d1      = body_[3];
        const uint8_t d2      = body_[4];
        const uint8_t seq     = body_[5];
        const uint8_t end     = body_[6];

        const uint8_t expected_end = END_BASE ^ seq ^ type;
        if (version != PROTO_VER || end != expected_end || channel == 0) {
            ++rejected_;
            return;
        }
        ++accepted_;

        Packet p{
            static_cast<PacketType>(type),
            channel,
            d1,
            d2,
            seq,
        };
        if (handler_) handler_(p);
    }

    Handler handler_;
    State   state_ = State::WaitStart;
    uint8_t body_[FRAME_BYTES - 1] = {0};
    uint8_t idx_ = 0;
    uint32_t accepted_ = 0;
    uint32_t rejected_ = 0;
};

}  // namespace vrpiano
