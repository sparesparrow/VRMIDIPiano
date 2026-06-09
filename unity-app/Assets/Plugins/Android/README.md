# Android Plugin: `BluetoothMidiBridge.aar`

Quest 1 lacks `android.media.midi`. We use Bluetooth Classic Serial (SPP)
directly. This folder is where the prebuilt `BluetoothMidiBridge.aar`
must live. Build it from the Java source in `BluetoothMidiBridge.java`
(see below) using Android Studio or `gradle bundleReleaseAar`.

## Java contract

```java
package ai.openclaw.vrpiano;

public class BluetoothMidiBridge {
    public BluetoothMidiBridge(android.content.Context ctx) { ... }
    public boolean connect(String deviceName);
    public boolean isConnected();
    public void    write(byte[] data);
    public void    disconnect();
    public void    setListener(Listener cb);

    public interface Listener { void onFrame(byte[] data); }
}
```

Internally it walks `BluetoothAdapter.getBondedDevices()`, picks the
device whose name equals the requested `deviceName`, opens an RFCOMM
socket to the well-known SPP UUID `00001101-0000-1000-8000-00805F9B34FB`,
then keeps a worker thread that reads 8-byte frames and posts them to
`Listener.onFrame`.

## Manifest additions

`unity-app/Assets/Plugins/Android/AndroidManifest.xml` must merge:

```xml
<uses-permission android:name="android.permission.BLUETOOTH" />
<uses-permission android:name="android.permission.BLUETOOTH_ADMIN" />
<uses-permission android:name="android.permission.BLUETOOTH_CONNECT"
                 tools:targetApi="s" />
```

## Pairing flow on Quest 1

1. On the Quest, go to *Settings → Devices → Bluetooth*.
2. Pair `VRPiano-Bridge` (the device name the ESP32 advertises).
3. Launch the app. `AndroidSppTransport.Connect()` will resolve the
   bonded device by name and open the SPP socket.

If pairing fails or the device is busy, the auto-reconnect loop in
`BluetoothMidiClient` will retry every 3 seconds.
