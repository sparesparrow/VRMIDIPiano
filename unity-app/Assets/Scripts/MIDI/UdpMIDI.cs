using System;
using UnityEngine;
using XRHardwareBridge;

namespace VRMIDIPiano
{
    /// <summary>
    /// Low-latency UDP transport for ESP32-S3 builds where Bluetooth Classic SPP is unavailable.
    /// </summary>
    public sealed class UdpMIDI : MonoBehaviour
    {
        [SerializeField] private string targetIp = "192.168.4.1";
        [SerializeField] private int targetPort = 5004;
        [SerializeField] private bool openOnStart = true;
        [SerializeField] private bool logFrames;

        private XRUdpTransport transport;

        public bool IsOpen { get { return transport != null && transport.IsOpen; } }

        private void Start()
        {
            if (openOnStart)
            {
                Open();
            }
        }

        private void OnDestroy()
        {
            Close();
        }

        public bool Open()
        {
            try
            {
                transport = new XRUdpTransport(targetIp, targetPort);
                return transport.Open();
            }
            catch (Exception ex)
            {
                Debug.LogError("UDP MIDI open failed: " + ex.Message);
                transport = null;
                return false;
            }
        }

        public void Close()
        {
            if (transport != null)
            {
                transport.Close();
                transport = null;
            }
        }

        public bool SendNoteOn(int midiNote, int velocity)
        {
            return SendFrame(MIDIProtocol.EncodeNoteOn(midiNote, velocity));
        }

        public bool SendNoteOff(int midiNote)
        {
            return SendFrame(MIDIProtocol.EncodeNoteOff(midiNote));
        }

        public bool SendKeyColor(int midiNote, Color32 color)
        {
            return SendFrame(MIDIProtocol.EncodeKeyColor(midiNote, color));
        }

        public bool SendFrame(byte[] frame)
        {
            if (!MIDIProtocol.IsValidFrame(frame))
            {
                return false;
            }

            if (transport == null && !Open())
            {
                return false;
            }

            try
            {
                bool sent = transport.Send(frame);
                if (logFrames)
                {
                    Debug.Log("UDP MIDI frame: " + BitConverter.ToString(frame));
                }

                return sent;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("UDP MIDI send failed: " + ex.Message);
                Close();
                return false;
            }
        }
    }
}