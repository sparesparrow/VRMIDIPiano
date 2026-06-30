using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR;

namespace VRMIDIPiano
{
    public enum MidiTransportMode
    {
        Bluetooth,
        Udp,
        Both,
    }

    [System.Serializable]
    public sealed class NoteOnEvent : UnityEvent<int, int>
    {
    }

    [System.Serializable]
    public sealed class NoteOffEvent : UnityEvent<int>
    {
    }

    /// <summary>
    /// Quest controller laser pointer that selects and plays VR piano keys.
    /// </summary>
    public sealed class VRPianoController : MonoBehaviour
    {
        [Header("Raycast")]
        [SerializeField] private Transform rayOrigin;
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private LayerMask keyLayerMask = ~0;
        [SerializeField] private float maxRayDistance = 8.0f;

        [Header("Input")]
        [SerializeField] private XRNode controllerNode = XRNode.RightHand;
        [Range(0.05f, 1.0f)]
        [SerializeField] private float triggerPressThreshold = 0.65f;
        [Range(0.0f, 0.95f)]
        [SerializeField] private float triggerReleaseThreshold = 0.35f;
        [SerializeField] private int defaultVelocity = 96;

        [Header("MIDI output")]
        [SerializeField] private MidiTransportMode transportMode = MidiTransportMode.Bluetooth;
        [SerializeField] private BluetoothMIDI bluetoothMIDI;
        [SerializeField] private UdpMIDI udpMIDI;

        [Header("Color mode")]
        [SerializeField] private bool colorAssignmentMode;
        [SerializeField] private ColorPicker colorPicker;

        [Header("Events")]
        [SerializeField] private NoteOnEvent onNoteOn = new NoteOnEvent();
        [SerializeField] private NoteOffEvent onNoteOff = new NoteOffEvent();

        private InputDevice inputDevice;
        private PianoKey hoveredKey;
        private PianoKey pressedKey;
        private bool triggerDown;
        private float triggerValue;

        public NoteOnEvent OnNoteOn { get { return onNoteOn; } }
        public NoteOffEvent OnNoteOff { get { return onNoteOff; } }

        public void PlayNoteOn(int midiNote, int velocity)
        {
            SendNoteOn(
                Mathf.Clamp(midiNote, MIDIProtocol.LowestPianoNote, MIDIProtocol.HighestPianoNote),
                Mathf.Clamp(velocity, 1, 127));
        }

        public void PlayNoteOff(int midiNote)
        {
            SendNoteOff(Mathf.Clamp(midiNote, MIDIProtocol.LowestPianoNote, MIDIProtocol.HighestPianoNote));
        }

        private void Awake()
        {
            if (rayOrigin == null)
            {
                rayOrigin = transform;
            }
        }

        private void Update()
        {
            UpdateRaycast();
            bool pressed = ReadTriggerPressed();

            if (pressed && !triggerDown)
            {
                HandleTriggerPressed();
            }
            else if (!pressed && triggerDown)
            {
                HandleTriggerReleased();
            }

            triggerDown = pressed;
        }

        public void SetColorAssignmentMode(bool enabled)
        {
            colorAssignmentMode = enabled;
        }

        private void UpdateRaycast()
        {
            Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);
            RaycastHit hit;
            PianoKey nextHoveredKey = null;
            float distance = maxRayDistance;

            if (Physics.Raycast(ray, out hit, maxRayDistance, keyLayerMask, QueryTriggerInteraction.Ignore))
            {
                nextHoveredKey = hit.collider.GetComponentInParent<PianoKey>();
                distance = hit.distance;
            }

            if (hoveredKey != nextHoveredKey)
            {
                if (hoveredKey != null)
                {
                    hoveredKey.SetHovered(false);
                }

                hoveredKey = nextHoveredKey;

                if (hoveredKey != null)
                {
                    hoveredKey.SetHovered(true);
                }
            }

            UpdateLineRenderer(distance, hoveredKey != null);
        }

        private void UpdateLineRenderer(float distance, bool hitKey)
        {
            if (lineRenderer == null)
            {
                return;
            }

            lineRenderer.enabled = true;
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, rayOrigin.position);
            lineRenderer.SetPosition(1, rayOrigin.position + rayOrigin.forward * distance);
            lineRenderer.startColor = hitKey ? Color.cyan : Color.white;
            lineRenderer.endColor = hitKey ? Color.cyan : Color.white;
        }

        private bool ReadTriggerPressed()
        {
#if UNITY_EDITOR
            triggerValue = Input.GetMouseButton(0) ? 1.0f : 0.0f;
#else
            if (!inputDevice.isValid)
            {
                inputDevice = InputDevices.GetDeviceAtXRNode(controllerNode);
            }

            if (!inputDevice.TryGetFeatureValue(CommonUsages.trigger, out triggerValue))
            {
                bool triggerButton;
                triggerValue = inputDevice.TryGetFeatureValue(CommonUsages.triggerButton, out triggerButton) && triggerButton
                    ? 1.0f
                    : 0.0f;
            }
#endif
            return triggerDown ? triggerValue > triggerReleaseThreshold : triggerValue >= triggerPressThreshold;
        }

        private void HandleTriggerPressed()
        {
            if (hoveredKey == null)
            {
                return;
            }

            if (colorAssignmentMode)
            {
                Color selectedColor = colorPicker == null ? Color.white : colorPicker.SelectedColor;
                hoveredKey.SetAssignedColor(selectedColor);
                SendKeyColor(hoveredKey.MidiNote, selectedColor);
                return;
            }

            if (hoveredKey.Press())
            {
                pressedKey = hoveredKey;
                SendNoteOn(pressedKey.MidiNote, CalculateVelocity());
            }
        }

        private void HandleTriggerReleased()
        {
            if (pressedKey == null)
            {
                return;
            }

            if (pressedKey.Release())
            {
                SendNoteOff(pressedKey.MidiNote);
            }

            pressedKey = null;
        }

        private int CalculateVelocity()
        {
            int velocity = Mathf.RoundToInt(Mathf.Lerp(defaultVelocity, 127, triggerValue));
            return Mathf.Clamp(velocity, 1, 127);
        }

        private void SendNoteOn(int midiNote, int velocity)
        {
            if ((transportMode == MidiTransportMode.Bluetooth || transportMode == MidiTransportMode.Both)
                && bluetoothMIDI != null)
            {
                bluetoothMIDI.SendNoteOn(midiNote, velocity);
            }

            if ((transportMode == MidiTransportMode.Udp || transportMode == MidiTransportMode.Both)
                && udpMIDI != null)
            {
                udpMIDI.SendNoteOn(midiNote, velocity);
            }

            onNoteOn.Invoke(midiNote, velocity);
        }

        private void SendNoteOff(int midiNote)
        {
            if ((transportMode == MidiTransportMode.Bluetooth || transportMode == MidiTransportMode.Both)
                && bluetoothMIDI != null)
            {
                bluetoothMIDI.SendNoteOff(midiNote);
            }

            if ((transportMode == MidiTransportMode.Udp || transportMode == MidiTransportMode.Both)
                && udpMIDI != null)
            {
                udpMIDI.SendNoteOff(midiNote);
            }

            onNoteOff.Invoke(midiNote);
        }

        private void SendKeyColor(int midiNote, Color color)
        {
            Color32 color32 = color;
            if ((transportMode == MidiTransportMode.Bluetooth || transportMode == MidiTransportMode.Both)
                && bluetoothMIDI != null)
            {
                bluetoothMIDI.SendKeyColor(midiNote, color32);
            }

            if ((transportMode == MidiTransportMode.Udp || transportMode == MidiTransportMode.Both)
                && udpMIDI != null)
            {
                udpMIDI.SendKeyColor(midiNote, color32);
            }
        }
    }
}