package com.vrmidipiano;

import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothSocket;

import java.io.IOException;
import java.io.OutputStream;
import java.util.Locale;
import java.util.Set;
import java.util.UUID;

public final class BluetoothBridge {
    private static final UUID SPP_UUID = UUID.fromString("00001101-0000-1000-8000-00805F9B34FB");
    private static BluetoothSocket socket;
    private static OutputStream outputStream;
    private static volatile boolean connecting;
    private static volatile boolean connected;
    private static volatile String lastError = "";

    private BluetoothBridge() {
    }

    public static synchronized boolean connect(final String targetNameOrAddress) {
        if (connected || connecting) {
            return true;
        }

        final BluetoothAdapter adapter = BluetoothAdapter.getDefaultAdapter();
        if (adapter == null) {
            lastError = "Bluetooth adapter not available";
            return false;
        }

        if (!adapter.isEnabled()) {
            lastError = "Bluetooth adapter is disabled";
            return false;
        }

        final BluetoothDevice device = findBondedDevice(adapter, targetNameOrAddress);
        if (device == null) {
            lastError = "Bonded Bluetooth device not found: " + targetNameOrAddress;
            return false;
        }

        connecting = true;
        lastError = "";
        Thread connectThread = new Thread(new Runnable() {
            @Override
            public void run() {
                BluetoothSocket candidate = null;
                try {
                    adapter.cancelDiscovery();
                    candidate = device.createInsecureRfcommSocketToServiceRecord(SPP_UUID);
                    candidate.connect();
                    synchronized (BluetoothBridge.class) {
                        socket = candidate;
                        outputStream = candidate.getOutputStream();
                        connected = true;
                        connecting = false;
                    }
                } catch (IOException insecureError) {
                    closeQuietly(candidate);
                    trySecureFallback(device, insecureError);
                }
            }
        }, "VRMIDI-BluetoothConnect");
        connectThread.setDaemon(true);
        connectThread.start();
        return true;
    }

    public static synchronized boolean sendFrame(byte[] frame) {
        if (!connected || outputStream == null) {
            lastError = "Bluetooth socket is not connected";
            return false;
        }

        if (frame == null || frame.length != 5 || frame[0] != (byte) 0xA5 || frame[4] != 0x5A) {
            lastError = "Invalid MIDI bridge frame";
            return false;
        }

        try {
            outputStream.write(frame);
            outputStream.flush();
            return true;
        } catch (IOException ex) {
            lastError = "Bluetooth write failed: " + ex.getMessage();
            disconnect();
            return false;
        }
    }

    public static synchronized void disconnect() {
        closeQuietly(outputStream);
        closeQuietly(socket);
        outputStream = null;
        socket = null;
        connected = false;
        connecting = false;
    }

    public static boolean isConnected() {
        return connected;
    }

    public static String getLastError() {
        return lastError;
    }

    private static BluetoothDevice findBondedDevice(BluetoothAdapter adapter, String targetNameOrAddress) {
        if (targetNameOrAddress == null) {
            return null;
        }

        String target = targetNameOrAddress.trim().toLowerCase(Locale.US);
        Set<BluetoothDevice> bondedDevices = adapter.getBondedDevices();
        for (BluetoothDevice device : bondedDevices) {
            String address = device.getAddress() == null ? "" : device.getAddress().toLowerCase(Locale.US);
            String name = device.getName() == null ? "" : device.getName().toLowerCase(Locale.US);
            if (target.equals(address) || target.equals(name)) {
                return device;
            }
        }

        return null;
    }

    private static void trySecureFallback(BluetoothDevice device, IOException firstError) {
        BluetoothSocket candidate = null;
        try {
            candidate = device.createRfcommSocketToServiceRecord(SPP_UUID);
            candidate.connect();
            synchronized (BluetoothBridge.class) {
                socket = candidate;
                outputStream = candidate.getOutputStream();
                connected = true;
                connecting = false;
            }
        } catch (IOException secureError) {
            closeQuietly(candidate);
            synchronized (BluetoothBridge.class) {
                lastError = "Bluetooth connect failed: " + firstError.getMessage()
                    + "; secure fallback failed: " + secureError.getMessage();
                connected = false;
                connecting = false;
            }
        }
    }

    private static void closeQuietly(Object closeable) {
        if (closeable == null) {
            return;
        }

        try {
            if (closeable instanceof OutputStream) {
                ((OutputStream) closeable).close();
            } else if (closeable instanceof BluetoothSocket) {
                ((BluetoothSocket) closeable).close();
            }
        } catch (IOException ignored) {
        }
    }
}