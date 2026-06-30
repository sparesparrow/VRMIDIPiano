using System;
using UnityEngine;
using XRHardwareBridge;

namespace VRMIDIPiano
{
    /// <summary>
    /// Shared Quest-to-ESP32 binary protocol helpers.
    /// Frame format is five bytes: START, MIDI note, velocity/value, command, END.
    /// </summary>
    public static class MIDIProtocol
    {
        public const byte StartByte = 0xA5;
        public const byte EndByte = 0x5A;
        public const byte CommandNoteOff = 0x80;
        public const byte CommandNoteOn = 0x90;
        public const byte CommandControlChange = 0xB0;
        public const byte CommandKeyColor = 0xC1;
        public const int FrameLength = 5;
        public const int LowestPianoNote = 21;
        public const int HighestPianoNote = 108;

        public static byte[] EncodeNoteOn(int midiNote, int velocity)
        {
            return XRMidiProtocol.EncodeNoteOn(midiNote, velocity);
        }

        public static byte[] EncodeNoteOff(int midiNote)
        {
            return XRMidiProtocol.EncodeNoteOff(midiNote);
        }

        public static byte[] EncodeControlChange(int controller, int value)
        {
            return XRMidiProtocol.EncodeControlChange(controller, value);
        }

        public static byte[] EncodeKeyColor(int midiNote, Color32 color)
        {
            return XRMidiProtocol.EncodeKeyColor(midiNote, color);
        }

        public static byte[] EncodeFrame(int data1, int data2, byte command)
        {
            return XRMidiProtocol.EncodeFrame(data1, data2, command);
        }

        public static bool IsValidFrame(byte[] frame)
        {
            return XRMidiProtocol.IsValidFrame(frame);
        }

        public static byte Clamp7Bit(int value)
        {
            return XRMidiProtocol.Clamp7Bit(value);
        }
    }
}