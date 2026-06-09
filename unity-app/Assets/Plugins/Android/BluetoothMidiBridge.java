// BluetoothMidiBridge.java — Android side of the Quest⇄ESP32 SPP link.
//
// Build into an .aar (Android Studio "Library" module) and drop the
// resulting BluetoothMidiBridge.aar next to this file. Unity will pack
// it into the APK automatically.
//
// Reference docs:
//   https://developer.android.com/develop/connectivity/bluetooth/connect-bluetooth-devices

package ai.openclaw.vrpiano;

import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothSocket;
import android.content.Context;
import android.util.Log;

import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.UUID;

public class BluetoothMidiBridge {
    private static final String TAG = "VRPianoBridge";
    private static final UUID SPP_UUID =
        UUID.fromString("00001101-0000-1000-8000-00805F9B34FB");

    public interface Listener { void onFrame(byte[] data); }

    private final Context ctx;
    private BluetoothAdapter adapter;
    private BluetoothSocket socket;
    private InputStream in;
    private OutputStream out;
    private Listener listener;
    private Thread reader;
    private volatile boolean running = false;

    public BluetoothMidiBridge(Context ctx) {
        this.ctx = ctx;
        this.adapter = BluetoothAdapter.getDefaultAdapter();
    }

    public boolean isConnected() {
        return socket != null && socket.isConnected();
    }

    public synchronized boolean connect(String deviceName) {
        if (isConnected()) return true;
        if (adapter == null) { Log.e(TAG, "no BT adapter"); return false; }
        BluetoothDevice target = null;
        try {
            for (BluetoothDevice d : adapter.getBondedDevices()) {
                if (deviceName.equals(d.getName())) { target = d; break; }
            }
        } catch (SecurityException se) {
            Log.e(TAG, "BT permission denied", se);
            return false;
        }
        if (target == null) { Log.w(TAG, "device not bonded: " + deviceName); return false; }

        try {
            socket = target.createRfcommSocketToServiceRecord(SPP_UUID);
            adapter.cancelDiscovery();
            socket.connect();
            in  = socket.getInputStream();
            out = socket.getOutputStream();
        } catch (IOException ioe) {
            Log.e(TAG, "connect failed", ioe);
            safeClose();
            return false;
        } catch (SecurityException se) {
            Log.e(TAG, "BT permission denied on connect", se);
            safeClose();
            return false;
        }
        startReader();
        Log.i(TAG, "connected to " + deviceName);
        return true;
    }

    public synchronized void write(byte[] data) {
        if (out == null) return;
        try { out.write(data); out.flush(); }
        catch (IOException ioe) { Log.w(TAG, "write failed", ioe); safeClose(); }
    }

    public synchronized void disconnect() { safeClose(); }

    public void setListener(Listener l) { this.listener = l; }

    private void startReader() {
        running = true;
        reader = new Thread(() -> {
            byte[] buf = new byte[8];
            while (running) {
                try {
                    int got = 0;
                    while (got < buf.length) {
                        int n = in.read(buf, got, buf.length - got);
                        if (n < 0) throw new IOException("EOF");
                        got += n;
                    }
                    Listener l = listener;
                    if (l != null) l.onFrame(buf.clone());
                } catch (IOException e) {
                    Log.w(TAG, "reader: " + e.getMessage());
                    safeClose();
                    return;
                }
            }
        }, "VRPiano-BT-Reader");
        reader.setDaemon(true);
        reader.start();
    }

    private synchronized void safeClose() {
        running = false;
        try { if (in  != null) in.close();  } catch (IOException ignored) {}
        try { if (out != null) out.close(); } catch (IOException ignored) {}
        try { if (socket != null) socket.close(); } catch (IOException ignored) {}
        in = null; out = null; socket = null;
    }
}
