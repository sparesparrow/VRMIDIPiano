// IBluetoothTransport.cs — strategy interface for sending the 8-byte frames.
// Lets us swap an Android RFCOMM SPP transport (on the Quest) for an
// in-Editor fake that logs to the console or writes to a Unix socket.
namespace VRPiano.Net {
    public interface IBluetoothTransport {
        bool IsConnected { get; }
        void Connect(string deviceName);
        void Disconnect();
        void Write(byte[] frame);
        // Optionally receive ping echoes; null if not supported.
        System.Action<byte[]> OnFrameReceived { get; set; }
    }
}
