// AndroidSppTransport.cs — JNI wrapper around the BluetoothMidiBridge.aar
// plugin (see unity-app/Assets/Plugins/Android/README.md).
//
// The Java plugin exposes:
//     boolean connect(String deviceName)
//     boolean isConnected()
//     void    write(byte[] data)
//     void    disconnect()
//     void    setListener(AndroidJavaProxy cb)
//
// Quest 1 (android.media.midi broken) -> we use RFCOMM SPP directly.
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace VRPiano.Net {
    public sealed class AndroidSppTransport : IBluetoothTransport {
        const string kClass = "ai.openclaw.vrpiano.BluetoothMidiBridge";

        AndroidJavaObject _bridge;
        System.Action<byte[]> _onFrame;

        public bool IsConnected =>
            _bridge != null && _bridge.Call<bool>("isConnected");

        public System.Action<byte[]> OnFrameReceived {
            get => _onFrame;
            set {
                _onFrame = value;
                _bridge?.Call("setListener", new FrameListener(value));
            }
        }

        public void Connect(string deviceName) {
            if (_bridge == null) {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var ctx = unity.GetStatic<AndroidJavaObject>("currentActivity")) {
                    _bridge = new AndroidJavaObject(kClass, ctx);
                }
            }
            _bridge.Call<bool>("connect", deviceName);
        }

        public void Disconnect() {
            _bridge?.Call("disconnect");
        }

        public void Write(byte[] frame) {
            if (_bridge == null) return;
            _bridge.Call("write", frame);
        }

        sealed class FrameListener : AndroidJavaProxy {
            readonly System.Action<byte[]> _cb;
            public FrameListener(System.Action<byte[]> cb)
                : base("ai.openclaw.vrpiano.BluetoothMidiBridge$Listener") { _cb = cb; }
            // Java calls: void onFrame(byte[] data)
            public void onFrame(AndroidJavaObject data) {
                if (_cb == null) return;
                var arr = AndroidJNIHelper.ConvertFromJNIArray<byte[]>(data.GetRawObject());
                _cb(arr);
            }
        }
    }
}
#endif
