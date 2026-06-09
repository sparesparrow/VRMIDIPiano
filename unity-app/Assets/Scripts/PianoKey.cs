// PianoKey.cs — one MonoBehaviour per visual key.
//
// Responsibilities:
//   * Fire OnPress / OnRelease callbacks when the laser hits + trigger pulled.
//   * Hold MIDI note number and paint color.
//   * Visual feedback (emissive flash + color swatch).
using UnityEngine;

namespace VRPiano {
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(MeshRenderer))]
    public class PianoKey : MonoBehaviour {
        public int midiNote = 60;        // 21..108
        public int keyIndex = 39;        // 0..87 (note - 21)
        public bool isBlack = false;
        public byte paletteIndex = 11;   // 0..11; 11 = white default

        MeshRenderer _mr;
        MaterialPropertyBlock _mpb;
        static readonly int kBaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int kEmissionId  = Shader.PropertyToID("_EmissionColor");

        public bool Pressed { get; private set; }
        public float LastPressTime { get; private set; }

        public System.Action<PianoKey, byte> OnPress;   // (key, velocity)
        public System.Action<PianoKey>       OnRelease;

        // The 12 swatches the player can paint with (matches ESP32 LedStrip).
        static readonly Color[] kPalette = new Color[] {
            new Color(0.95f, 0.18f, 0.18f),  // 0 red
            new Color(0.99f, 0.55f, 0.10f),  // 1 orange
            new Color(0.98f, 0.88f, 0.13f),  // 2 yellow
            new Color(0.62f, 0.92f, 0.20f),  // 3 lime
            new Color(0.13f, 0.79f, 0.27f),  // 4 green
            new Color(0.07f, 0.69f, 0.55f),  // 5 teal
            new Color(0.13f, 0.83f, 0.92f),  // 6 cyan
            new Color(0.20f, 0.59f, 0.95f),  // 7 azure
            new Color(0.21f, 0.27f, 0.92f),  // 8 blue
            new Color(0.55f, 0.30f, 0.92f),  // 9 violet
            new Color(0.92f, 0.27f, 0.78f),  // 10 magenta
            new Color(0.95f, 0.95f, 0.95f),  // 11 white
        };
        public static Color PaletteColor(byte i) => kPalette[Mathf.Clamp(i, 0, 11)];

        void Awake() {
            _mr = GetComponent<MeshRenderer>();
            _mpb = new MaterialPropertyBlock();
            ApplyColor();
        }

        public void SetColor(byte palette) {
            paletteIndex = (byte)Mathf.Clamp(palette, 0, 11);
            ApplyColor();
        }

        void ApplyColor() {
            _mr.GetPropertyBlock(_mpb);
            var c = PaletteColor(paletteIndex);
            _mpb.SetColor(kBaseColorId, isBlack ? c * 0.5f : c);
            _mr.SetPropertyBlock(_mpb);
        }

        public void Press(byte velocity) {
            if (Pressed) return;
            Pressed = true;
            LastPressTime = Time.unscaledTime;
            _mr.GetPropertyBlock(_mpb);
            _mpb.SetColor(kEmissionId,
                PaletteColor(paletteIndex) * (velocity / 127f) * 2.5f);
            _mr.SetPropertyBlock(_mpb);
            OnPress?.Invoke(this, velocity);
        }

        public void Release() {
            if (!Pressed) return;
            Pressed = false;
            _mr.GetPropertyBlock(_mpb);
            _mpb.SetColor(kEmissionId, Color.black);
            _mr.SetPropertyBlock(_mpb);
            OnRelease?.Invoke(this);
        }
    }
}
