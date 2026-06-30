using UnityEngine;
using UnityEngine.Events;

namespace VRMIDIPiano
{
    [System.Serializable]
    public sealed class ColorChangedEvent : UnityEvent<Color>
    {
    }

    /// <summary>
    /// Small VR-friendly palette model. Hook buttons to SelectColor(index) or SelectNext/Previous.
    /// </summary>
    public sealed class ColorPicker : MonoBehaviour
    {
        [SerializeField]
        private Color[] palette =
        {
            Color.white,
            new Color(0.95f, 0.04f, 0.29f, 1.0f),
            new Color(0.02f, 0.39f, 0.98f, 1.0f),
            new Color(0.0f, 0.8f, 0.4f, 1.0f),
            new Color(1.0f, 0.75f, 0.05f, 1.0f),
            new Color(0.55f, 0.2f, 1.0f, 1.0f),
        };

        [SerializeField] private int selectedIndex;
        [SerializeField] private ColorChangedEvent onColorChanged = new ColorChangedEvent();

        public Color SelectedColor
        {
            get
            {
                if (palette == null || palette.Length == 0)
                {
                    return Color.white;
                }

                selectedIndex = Mathf.Clamp(selectedIndex, 0, palette.Length - 1);
                return palette[selectedIndex];
            }
        }

        public ColorChangedEvent OnColorChanged { get { return onColorChanged; } }

        public void SelectColor(int index)
        {
            if (palette == null || palette.Length == 0)
            {
                selectedIndex = 0;
                onColorChanged.Invoke(Color.white);
                return;
            }

            selectedIndex = Mathf.Clamp(index, 0, palette.Length - 1);
            onColorChanged.Invoke(SelectedColor);
        }

        public void SelectNext()
        {
            if (palette == null || palette.Length == 0)
            {
                return;
            }

            SelectColor((selectedIndex + 1) % palette.Length);
        }

        public void SelectPrevious()
        {
            if (palette == null || palette.Length == 0)
            {
                return;
            }

            SelectColor((selectedIndex + palette.Length - 1) % palette.Length);
        }

        public void ApplySelectedColor(PianoKey key)
        {
            if (key != null)
            {
                key.SetAssignedColor(SelectedColor);
            }
        }
    }
}