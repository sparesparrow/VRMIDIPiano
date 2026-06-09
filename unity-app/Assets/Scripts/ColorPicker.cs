// ColorPicker.cs — small HUD that shows the current paint color.
// Real palette logic lives in PianoKey; this is just UI.
using UnityEngine;

namespace VRPiano {
    public class ColorPicker : MonoBehaviour {
        public byte currentPalette = 11;   // 0..11
        public MeshRenderer swatchRenderer; // a small sphere on the off-hand

        MaterialPropertyBlock _mpb;
        static readonly int kBaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake() {
            _mpb = new MaterialPropertyBlock();
            Apply();
        }

        public void Cycle(int delta) {
            int n = (currentPalette + delta + 12) % 12;
            currentPalette = (byte)n;
            Apply();
        }

        public void Set(byte palette) {
            currentPalette = (byte)Mathf.Clamp(palette, 0, 11);
            Apply();
        }

        void Apply() {
            if (swatchRenderer == null) return;
            swatchRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(kBaseColorId, PianoKey.PaletteColor(currentPalette));
            swatchRenderer.SetPropertyBlock(_mpb);
        }
    }
}
