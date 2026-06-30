using System;
using UnityEngine;

namespace XRHardwareBridge
{
    public static class XRMidiProtocol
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
            return EncodeFrame(midiNote, Math.Max(1, velocity), CommandNoteOn);
        }

        public static byte[] EncodeNoteOff(int midiNote)
        {
            return EncodeFrame(midiNote, 0, CommandNoteOff);
        }

        public static byte[] EncodeControlChange(int controller, int value)
        {
            return EncodeFrame(controller, value, CommandControlChange);
        }

        public static byte[] EncodeKeyColor(int midiNote, Color32 color)
        {
            return EncodeFrame(midiNote, PackRgb332(color), CommandKeyColor);
        }

        public static byte[] EncodeFrame(int data1, int data2, byte command)
        {
            if (!IsSupportedCommand(command))
            {
                throw new ArgumentOutOfRangeException("command", command, "Unsupported XR bridge command.");
            }

            return new[] { StartByte, Clamp7Bit(data1), Clamp7Bit(data2), command, EndByte };
        }

        public static bool IsValidFrame(byte[] frame)
        {
            return frame != null
                && frame.Length == FrameLength
                && frame[0] == StartByte
                && frame[FrameLength - 1] == EndByte
                && IsSupportedCommand(frame[3]);
        }

        public static byte PackRgb332(Color32 color)
        {
            int red = (color.r >> 5) & 0x07;
            int green = (color.g >> 5) & 0x07;
            int blue = color.b >= 128 ? 1 : 0;
            return (byte)((red << 4) | (green << 1) | blue);
        }

        public static Color32 UnpackRgb332(byte packed)
        {
            byte red = (byte)((((packed >> 4) & 0x07) * 255) / 7);
            byte green = (byte)((((packed >> 1) & 0x07) * 255) / 7);
            byte blue = (byte)((packed & 0x01) != 0 ? 255 : 0);
            return new Color32(red, green, blue, 255);
        }

        public static byte Clamp7Bit(int value)
        {
            if (value < 0)
            {
                return 0;
            }

            if (value > 127)
            {
                return 127;
            }

            return (byte)value;
        }

        public static bool IsSupportedCommand(byte command)
        {
            return command == CommandNoteOn
                || command == CommandNoteOff
                || command == CommandControlChange
                || command == CommandKeyColor;
        }
    }
}