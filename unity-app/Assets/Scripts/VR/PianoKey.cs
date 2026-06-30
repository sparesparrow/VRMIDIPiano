using UnityEngine;

namespace VRMIDIPiano
{
    [RequireComponent(typeof(Collider))]
    public sealed class PianoKey : MonoBehaviour
    {
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");

        [Range(MIDIProtocol.LowestPianoNote, MIDIProtocol.HighestPianoNote)]
        [SerializeField] private int midiNote = 60;
        [SerializeField] private Color assignedColor = Color.white;
        [SerializeField] private Color hoverColor = new Color(0.0f, 0.8f, 1.0f, 1.0f);
        [SerializeField] private Color pressedColor = new Color(1.0f, 0.15f, 0.45f, 1.0f);
        [SerializeField] private bool persistAssignedColor = true;

        private Renderer keyRenderer;
        private MaterialPropertyBlock propertyBlock;
        private bool isHovered;
        private bool isPressed;

        public int MidiNote
        {
            get { return midiNote; }
            set
            {
                midiNote = Mathf.Clamp(value, MIDIProtocol.LowestPianoNote, MIDIProtocol.HighestPianoNote);
                LoadAssignedColor();
                UpdateVisual();
            }
        }

        public Color AssignedColor { get { return assignedColor; } }
        public bool IsPressed { get { return isPressed; } }

        private void Awake()
        {
            keyRenderer = GetComponentInChildren<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
            LoadAssignedColor();
            UpdateVisual();
        }

        public void SetAssignedColor(Color color)
        {
            assignedColor = color;
            SaveAssignedColor();
            UpdateVisual();
        }

        public void SetHovered(bool hovered)
        {
            if (isHovered == hovered)
            {
                return;
            }

            isHovered = hovered;
            UpdateVisual();
        }

        public bool Press()
        {
            if (isPressed)
            {
                return false;
            }

            isPressed = true;
            UpdateVisual();
            return true;
        }

        public bool Release()
        {
            if (!isPressed)
            {
                return false;
            }

            isPressed = false;
            UpdateVisual();
            return true;
        }

        private void UpdateVisual()
        {
            if (keyRenderer == null)
            {
                return;
            }

            Color visualColor = isPressed ? pressedColor : isHovered ? hoverColor : assignedColor;
            keyRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorProperty, visualColor);
            propertyBlock.SetColor(BaseColorProperty, visualColor);
            keyRenderer.SetPropertyBlock(propertyBlock);
        }

        private void LoadAssignedColor()
        {
            if (!persistAssignedColor)
            {
                return;
            }

            string key = GetColorPreferenceKey();
            if (!PlayerPrefs.HasKey(key))
            {
                return;
            }

            Color parsedColor;
            if (ColorUtility.TryParseHtmlString("#" + PlayerPrefs.GetString(key), out parsedColor))
            {
                assignedColor = parsedColor;
            }
        }

        private void SaveAssignedColor()
        {
            if (!persistAssignedColor)
            {
                return;
            }

            PlayerPrefs.SetString(GetColorPreferenceKey(), ColorUtility.ToHtmlStringRGBA(assignedColor));
            PlayerPrefs.Save();
        }

        private string GetColorPreferenceKey()
        {
            return "VRMIDIPiano.KeyColor." + midiNote;
        }
    }
}