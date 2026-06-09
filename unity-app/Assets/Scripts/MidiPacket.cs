// MidiPacket.cs — wire-format encoder for the Quest⇄ESP32 binary link.
// Mirrors esp32-firmware/src/Protocol.h exactly. Keep in sync.
using System;

namespace VRPiano.Net {
    public enum PacketType : byte {
        NoteOn    = 0x01,
        NoteOff   = 0x02,
        CC        = 0x03,
        PitchBend = 0x04,
        Ping      = 0x05,
        Color     = 0xFE,
        Error     = 0xFF,
    }

    public static class MidiPacket {
        public const byte StartByte = 0xA5;
        public const byte Version   = 0x01;
        public const byte EndBase   = 0xC3;
        public const int  FrameSize = 8;

        // Reused per-call to avoid GC churn on the hot path.
        [ThreadStatic] static byte[] s_buf;

        public static byte[] Build(PacketType type, byte channel1based,
                                   byte d1, byte d2, byte seq) {
            if (s_buf == null) s_buf = new byte[FrameSize];
            s_buf[0] = StartByte;
            s_buf[1] = Version;
            s_buf[2] = (byte)type;
            s_buf[3] = (byte)(channel1based & 0x0F);
            s_buf[4] = d1;
            s_buf[5] = d2;
            s_buf[6] = seq;
            s_buf[7] = (byte)(EndBase ^ seq ^ (byte)type);
            return s_buf;
        }

        public static byte[] BuildCopy(PacketType type, byte channel,
                                       byte d1, byte d2, byte seq) {
            var src = Build(type, channel, d1, d2, seq);
            var copy = new byte[FrameSize];
            Array.Copy(src, copy, FrameSize);
            return copy;
        }
    }
}
