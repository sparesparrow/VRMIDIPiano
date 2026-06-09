// PianoLayout.cs — builds 88 PianoKey instances at runtime so you don't
// have to hand-place them in the Scene. Attach this to an empty GameObject;
// the keys become its children.
//
// Geometry: white keys 23 mm wide × 150 mm long, black keys 13 mm × 95 mm.
// All distances in metres — Quest world units.
using System.Collections.Generic;
using UnityEngine;

namespace VRPiano {
    public class PianoLayout : MonoBehaviour {
        public Material whiteKeyMat;
        public Material blackKeyMat;
        public float whiteWidth  = 0.023f;
        public float whiteLength = 0.150f;
        public float keyHeight   = 0.015f;
        public float blackWidth  = 0.013f;
        public float blackLength = 0.095f;
        public float blackLift   = 0.008f;

        public List<PianoKey> Keys { get; private set; } = new List<PianoKey>();

        // Pattern of white-key offsets per octave (in white-key units).
        static readonly int[] kKeyClassWhiteIndex = { 0, -1, 1, -1, 2, 3, -1, 4, -1, 5, -1, 6 };

        void Awake() { Build(); }

        public void Build() {
            // Clear any prior children.
            for (int i = transform.childCount - 1; i >= 0; --i)
                DestroyImmediate(transform.GetChild(i).gameObject);
            Keys.Clear();

            // First pass: white keys, sequential X.
            int whiteIdx = 0;
            for (int note = 21; note <= 108; ++note) {
                int kc = note % 12;
                if (kKeyClassWhiteIndex[kc] < 0) continue;
                float x = whiteIdx * whiteWidth;
                Keys.Add(MakeKey(note, x, isBlack: false));
                whiteIdx++;
            }

            // Second pass: black keys, positioned between neighbors.
            for (int note = 21; note <= 108; ++note) {
                int kc = note % 12;
                if (kKeyClassWhiteIndex[kc] >= 0) continue;   // white key
                // The previous white key's index gives the X reference.
                int prevWhiteNote = note - 1;
                while (kKeyClassWhiteIndex[prevWhiteNote % 12] < 0) --prevWhiteNote;
                float xPrev = WhitePosition(prevWhiteNote);
                float x = xPrev + whiteWidth * 0.75f;
                Keys.Add(MakeKey(note, x, isBlack: true));
            }
        }

        float WhitePosition(int note) {
            int n = 0;
            for (int m = 21; m < note; ++m) {
                if (kKeyClassWhiteIndex[m % 12] >= 0) n++;
            }
            return n * whiteWidth;
        }

        PianoKey MakeKey(int midiNote, float x, bool isBlack) {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Key_{midiNote:D3}_{(isBlack ? "B" : "W")}";
            go.transform.SetParent(transform, worldPositionStays: false);
            float w = isBlack ? blackWidth  : whiteWidth;
            float l = isBlack ? blackLength : whiteLength;
            float y = isBlack ? blackLift   : 0f;
            go.transform.localScale = new Vector3(w * 0.96f, keyHeight, l);
            go.transform.localPosition = new Vector3(x, y, l * 0.5f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = isBlack ? blackKeyMat : whiteKeyMat;
            var key = go.AddComponent<PianoKey>();
            key.midiNote = midiNote;
            key.keyIndex = midiNote - 21;
            key.isBlack  = isBlack;
            key.paletteIndex = (byte)(isBlack ? 8 : 11);
            return key;
        }
    }
}
