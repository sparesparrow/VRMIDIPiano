// Protocol.test.cpp — minimal native-host test for FrameParser.
//
// Build with the system compiler (no Arduino):
//     g++ -std=c++17 -I../src -DARDUINO=0 -DARDUINO_HOST_TEST=1 \
//         Protocol.test.cpp -o protocol_test && ./protocol_test
//
// Only the parts of Arduino.h that Protocol.h actually uses are stubbed.
#include <cassert>
#include <cstdint>
#include <cstdio>
#include <cstddef>

// Stub Arduino.h
struct ArduinoStub { void shim() {} };
#define HOST_TEST 1

namespace ArduinoShim { using uint8_t  = ::uint8_t; }
// Provide the few types/macros Protocol.h needs.
using ::uint8_t; using ::uint32_t; using ::size_t;
#define ARDUINO 0

#include "Protocol.h"

using namespace vrpiano;

static int g_calls = 0;
static Packet g_last{};

void cb(const Packet& p) { ++g_calls; g_last = p; }

static void feed(FrameParser& fp, const uint8_t* buf, size_t n) {
    for (size_t i = 0; i < n; ++i) fp.feed(buf[i]);
}

int main() {
    FrameParser fp(cb);

    // 1. Valid NoteOn C4 vel 100, channel 1, seq 7.
    uint8_t f1[8] = {0xA5, 0x01, 0x01, 0x01, 60, 100, 7,
                     (uint8_t)(0xC3 ^ 7 ^ 0x01)};
    feed(fp, f1, 8);
    assert(g_calls == 1);
    assert(g_last.type == PacketType::NoteOn);
    assert(g_last.data1 == 60);
    assert(g_last.data2 == 100);
    assert(g_last.seq   == 7);

    // 2. Garbage byte then valid frame — parser must resync.
    uint8_t junk = 0x77;
    fp.feed(junk);
    feed(fp, f1, 8);
    assert(g_calls == 2);

    // 3. Bad XOR check — must be rejected.
    uint8_t f3[8] = {0xA5, 0x01, 0x01, 0x01, 60, 100, 7, 0x00};
    feed(fp, f3, 8);
    assert(g_calls == 2);
    assert(fp.framesRejected() == 1);

    // 4. Wrong version — must be rejected.
    uint8_t f4[8] = {0xA5, 0x99, 0x01, 0x01, 60, 100, 7,
                     (uint8_t)(0xC3 ^ 7 ^ 0x01)};
    feed(fp, f4, 8);
    assert(g_calls == 2);

    // 5. Channel 0 — rejected by parser.
    uint8_t f5[8] = {0xA5, 0x01, 0x01, 0x00, 60, 100, 7,
                     (uint8_t)(0xC3 ^ 7 ^ 0x01)};
    feed(fp, f5, 8);
    assert(g_calls == 2);

    std::printf("Protocol tests OK (calls=%d, rejected=%u)\n",
                g_calls, fp.framesRejected());
    return 0;
}
