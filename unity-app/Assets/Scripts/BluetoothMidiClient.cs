// BluetoothMidiClient.cs — chooses a transport per platform and exposes
// a tiny send-API tailored to the 8-byte protocol.
using System.Collections;
using UnityEngine;

namespace VRPiano.Net {
    public class BluetoothMidiClient : MonoBehaviour {
        [Tooltip("Bluetooth Classic device name advertised by the ESP32.")]
        public string deviceName = "VRPiano-Bridge";

        public bool IsConnected => _transport != null && _transport.IsConnected;

        IBluetoothTransport _transport;
        byte _seq;

        void Awake() {
#if UNITY_ANDROID && !UNITY_EDITOR
            _transport = new AndroidSppTransport();
#else
            _transport = new EditorLoggingTransport();
#endif
        }

        void OnEnable() { StartCoroutine(ReconnectLoop()); }
        void OnDisable() { _transport?.Disconnect(); }

        IEnumerator ReconnectLoop() {
            var wait = new WaitForSeconds(3f);
            while (true) {
                if (!IsConnected) {
                    try { _transport.Connect(deviceName); }
                    catch (System.Exception e) { Debug.LogWarning("[bt] connect failed: " + e); }
                }
                yield return wait;
            }
        }

        public void SendNoteOn(byte channel, byte note, byte velocity) =>
            Send(PacketType.NoteOn, channel, note, velocity);

        public void SendNoteOff(byte channel, byte note) =>
            Send(PacketType.NoteOff, channel, note, 0);

        public void SendCC(byte channel, byte cc, byte value) =>
            Send(PacketType.CC, channel, cc, value);

        public void SendColor(byte keyIndex, byte palette) =>
            Send(PacketType.Color, 1, keyIndex, palette);

        public void SendPing() =>
            Send(PacketType.Ping, 1, 0, 0);

        void Send(PacketType type, byte channel, byte d1, byte d2) {
            if (_transport == null) return;
            var frame = MidiPacket.Build(type, channel, d1, d2, _seq++);
            try { _transport.Write(frame); }
            catch (System.Exception e) { Debug.LogWarning("[bt] write failed: " + e); }
        }
    }

    // Console transport used in the Editor / desktop builds for dry-run.
    public sealed class EditorLoggingTransport : IBluetoothTransport {
        public bool IsConnected => true;
        public System.Action<byte[]> OnFrameReceived { get; set; }
        public void Connect(string name) =>
            Debug.Log($"[bt:editor] would connect to {name}");
        public void Disconnect() {}
        public void Write(byte[] frame) {
            Debug.Log($"[bt:editor] tx {System.BitConverter.ToString(frame)}");
        }
    }
}
