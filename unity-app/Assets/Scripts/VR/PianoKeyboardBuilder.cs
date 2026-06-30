using UnityEngine;

namespace VRMIDIPiano
{
    /// <summary>
    /// Editor/runtime helper that lays out an 88-key piano from A0 to C8.
    /// </summary>
    public sealed class PianoKeyboardBuilder : MonoBehaviour
    {
        [SerializeField] private GameObject whiteKeyPrefab;
        [SerializeField] private GameObject blackKeyPrefab;
        [SerializeField] private Transform keyParent;
        [SerializeField] private float whiteKeySpacing = 0.045f;
        [SerializeField] private float blackKeyYOffset = 0.018f;
        [SerializeField] private float blackKeyZOffset = 0.055f;

        [ContextMenu("Build 88 Key Piano")]
        public void BuildKeyboard()
        {
            if (whiteKeyPrefab == null || blackKeyPrefab == null)
            {
                Debug.LogError("Assign white and black key prefabs before building the keyboard.");
                return;
            }

            if (keyParent == null)
            {
                keyParent = transform;
            }

            ClearKeyboard();

            int whiteIndex = 0;
            for (int note = MIDIProtocol.LowestPianoNote; note <= MIDIProtocol.HighestPianoNote; note++)
            {
                bool black = IsBlackKey(note);
                GameObject prefab = black ? blackKeyPrefab : whiteKeyPrefab;
                Vector3 position = black
                    ? new Vector3((whiteIndex - 0.5f) * whiteKeySpacing, blackKeyYOffset, blackKeyZOffset)
                    : new Vector3(whiteIndex * whiteKeySpacing, 0.0f, 0.0f);

                GameObject key = Instantiate(prefab, keyParent);
                key.name = GetNoteName(note) + "_" + note;
                key.transform.localPosition = position;
                key.transform.localRotation = Quaternion.identity;

                PianoKey pianoKey = key.GetComponent<PianoKey>();
                if (pianoKey == null)
                {
                    pianoKey = key.AddComponent<PianoKey>();
                }

                pianoKey.MidiNote = note;

                if (!black)
                {
                    whiteIndex++;
                }
            }
        }

        [ContextMenu("Clear Keyboard")]
        public void ClearKeyboard()
        {
            if (keyParent == null)
            {
                keyParent = transform;
            }

            for (int i = keyParent.childCount - 1; i >= 0; i--)
            {
                Transform child = keyParent.GetChild(i);
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    DestroyImmediate(child.gameObject);
                }
                else
#endif
                {
                    Destroy(child.gameObject);
                }
            }
        }

        private static bool IsBlackKey(int midiNote)
        {
            int pitchClass = midiNote % 12;
            return pitchClass == 1 || pitchClass == 3 || pitchClass == 6 || pitchClass == 8 || pitchClass == 10;
        }

        private static string GetNoteName(int midiNote)
        {
            string[] names = { "C", "Cs", "D", "Ds", "E", "F", "Fs", "G", "Gs", "A", "As", "B" };
            int octave = (midiNote / 12) - 1;
            return names[midiNote % 12] + octave;
        }
    }
}