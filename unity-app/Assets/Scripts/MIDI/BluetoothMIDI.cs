using UnityEngine;

namespace VRMIDIPiano
{
    /// <summary>
    /// Android Bluetooth Classic SPP transport for Quest devices.
    /// Uses the native Android plugin at com.vrmidipiano.BluetoothBridge.
    /// </summary>
    public sealed class BluetoothMIDI : MonoBehaviour
    {
        [Header("Bluetooth target")]
        [Tooltip("Bonded ESP32 Bluetooth name or MAC address.")]
        [SerializeField] private string targetDevice = "VRMIDI-ESP32";
        [SerializeField] private bool connectOnStart = true;
        [SerializeField] private bool logFrames;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass bridge;
#endif

        public string TargetDevice
        {
            get { return targetDevice; }
            set { targetDevice = value; }
        }

        public bool IsConnected
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                EnsureBridge();
                return bridge != null && bridge.CallStatic<bool>("isConnected");
#else
                return true;
#endif
            }
        }

        private void Awake()
        {
            EnsureBridge();
        }

        private void Start()
        {
            if (connectOnStart)
            {
                Connect();
            }
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        public bool Connect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureBridge();
            if (bridge == null)
            {
                Debug.LogError("BluetoothBridge Java class is unavailable.");
                return false;
            }

            bool started = bridge.CallStatic<bool>("connect", targetDevice);
            if (!started)
            {
                Debug.LogError("Bluetooth connection failed to start: " + GetLastError());
            }

            return started;
#else
            Debug.Log("BluetoothMIDI editor stub connected to " + targetDevice + ".");
            return true;
#endif
        }

        public void Disconnect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureBridge();
            if (bridge != null)
            {
                bridge.CallStatic("disconnect");
            }
#endif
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
                Debug.LogWarning("Rejected invalid MIDI bridge frame.");
                return false;
            }

            if (logFrames)
            {
                Debug.Log("BT MIDI frame: " + System.BitConverter.ToString(frame));
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureBridge();
            if (bridge == null)
            {
                return false;
            }

            bool sent = bridge.CallStatic<bool>("sendFrame", frame);
            if (!sent)
            {
                Debug.LogWarning("Bluetooth MIDI send failed: " + GetLastError());
            }

            return sent;
#else
            return true;
#endif
        }

        public string GetLastError()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureBridge();
            return bridge == null ? "BluetoothBridge unavailable" : bridge.CallStatic<string>("getLastError");
#else
            return string.Empty;
#endif
        }

        private void EnsureBridge()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridge == null)
            {
                bridge = new AndroidJavaClass("com.vrmidipiano.BluetoothBridge");
            }
#endif
        }
    }
}