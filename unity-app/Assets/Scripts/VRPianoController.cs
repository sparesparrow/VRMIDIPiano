// VRPianoController.cs — top-level scene script that wires together:
//   * PianoLayout (the 88 keys)
//   * Two RaycastPointers (left/right Touch controllers)
//   * ColorPicker (current paint swatch)
//   * BluetoothMidiClient (sends frames to the ESP32)
//
// Attach to one empty GameObject called "VRPiano" in the scene. The
// inspector should reference the two RaycastPointer components on the
// OVRControllerPrefab children.
using UnityEngine;

namespace VRPiano {
    public class VRPianoController : MonoBehaviour {
        public PianoLayout       layout;
        public RaycastPointer    leftPointer;
        public RaycastPointer    rightPointer;
        public ColorPicker       colorPicker;
        public Net.BluetoothMidiClient midi;
        public byte midiChannel = 1;

        void Awake() {
            if (layout == null)      layout      = GetComponentInChildren<PianoLayout>();
            if (colorPicker == null) colorPicker = GetComponentInChildren<ColorPicker>();
            if (midi == null)        midi        = GetComponent<Net.BluetoothMidiClient>();

            HookPointer(leftPointer);
            HookPointer(rightPointer);

            // Restore saved per-key colors.
            for (int i = 0; i < layout.Keys.Count; ++i) {
                int saved = PlayerPrefs.GetInt(KeyColorPref(i), -1);
                if (saved >= 0 && saved < 12) {
                    layout.Keys[i].SetColor((byte)saved);
                    if (midi != null) midi.SendColor((byte)layout.Keys[i].keyIndex, (byte)saved);
                }
            }
        }

        void HookPointer(RaycastPointer p) {
            if (p == null) return;
            p.OnKeyPressed   += OnKeyPressed;
            p.OnKeyReleased  += OnKeyReleased;
            p.OnPaletteChanged += d => { colorPicker?.Cycle(d); };
        }

        void OnKeyPressed(PianoKey key, byte velocity) {
            // Paint the key with the current swatch.
            if (colorPicker != null) {
                byte palette = colorPicker.currentPalette;
                if (key.paletteIndex != palette) {
                    key.SetColor(palette);
                    PlayerPrefs.SetInt(KeyColorPref(key.keyIndex), palette);
                    midi?.SendColor((byte)key.keyIndex, palette);
                }
            }
            key.Press(velocity);
            midi?.SendNoteOn(midiChannel, (byte)key.midiNote, velocity);
        }

        void OnKeyReleased(PianoKey key) {
            key.Release();
            midi?.SendNoteOff(midiChannel, (byte)key.midiNote);
        }

        static string KeyColorPref(int idx) => $"vrpiano.color.{idx}";
    }
}
