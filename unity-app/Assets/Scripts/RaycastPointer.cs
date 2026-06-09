// RaycastPointer.cs — laser pointer from one Quest controller.
//
// Reads OVRInput trigger + thumbstick; raycasts forward each FixedUpdate;
// reports the currently hit PianoKey to a delegate. Velocity at note-on
// is sampled from controller angular velocity.
using UnityEngine;

namespace VRPiano {
    public class RaycastPointer : MonoBehaviour {
        public enum Hand { Left, Right }

        [Header("Controller")]
        public Hand hand = Hand.Right;
        public float maxDistance = 5f;
        public LayerMask hitMask = ~0;

        [Header("Visuals")]
        public LineRenderer line;
        public float lineWidth = 0.005f;
        public Color lineColorIdle = new Color(1f, 1f, 1f, 0.35f);
        public Color lineColorHit  = new Color(0.2f, 1f, 0.4f, 0.95f);

        // Callbacks consumed by VRPianoController.
        public System.Action<PianoKey, byte> OnKeyPressed;
        public System.Action<PianoKey>       OnKeyReleased;
        public System.Action<int>            OnPaletteChanged; // ±1 from stick

        PianoKey _currentlyHit;
        PianoKey _heldKey;
        bool _triggerWasDown;
        Vector2 _lastStick;

        OVRInput.Controller _controller =>
            hand == Hand.Left ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        OVRInput.RawAxis1D _triggerAxis =>
            hand == Hand.Left ? OVRInput.RawAxis1D.LIndexTrigger
                              : OVRInput.RawAxis1D.RIndexTrigger;
        OVRInput.RawAxis2D _stickAxis =>
            hand == Hand.Left ? OVRInput.RawAxis2D.LThumbstick
                              : OVRInput.RawAxis2D.RThumbstick;

        void Awake() {
            if (line == null) line = GetComponent<LineRenderer>();
            if (line != null) {
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.startWidth = lineWidth;
                line.endWidth   = lineWidth;
            }
        }

        void FixedUpdate() {
            Vector3 origin = transform.position;
            Vector3 dir    = transform.forward;
            Vector3 endPt  = origin + dir * maxDistance;
            bool gotHit = false;

            if (Physics.Raycast(origin, dir, out var hit, maxDistance, hitMask,
                                QueryTriggerInteraction.Collide)) {
                endPt = hit.point;
                _currentlyHit = hit.collider.GetComponentInParent<PianoKey>();
                gotHit = _currentlyHit != null;
            } else {
                _currentlyHit = null;
            }

            UpdateLine(origin, endPt, gotHit);
            HandleTrigger();
            HandleStick();
        }

        void UpdateLine(Vector3 a, Vector3 b, bool hitting) {
            if (line == null) return;
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            var c = hitting ? lineColorHit : lineColorIdle;
            line.startColor = c; line.endColor = c;
        }

        void HandleTrigger() {
            float t = OVRInput.Get(_triggerAxis, _controller);
            bool down = t > 0.5f;

            if (down && !_triggerWasDown) {
                if (_currentlyHit != null) {
                    byte v = CalcVelocity();
                    _heldKey = _currentlyHit;
                    OnKeyPressed?.Invoke(_heldKey, v);
                }
            } else if (!down && _triggerWasDown) {
                if (_heldKey != null) {
                    OnKeyReleased?.Invoke(_heldKey);
                    _heldKey = null;
                }
            }
            _triggerWasDown = down;
        }

        byte CalcVelocity() {
            Vector3 omega = OVRInput.GetLocalControllerAngularVelocity(_controller);
            float mag = omega.magnitude;
            // v = clamp(round(64 + 63*tanh(|ω|/4)), 1, 127)
            float v = 64f + 63f * (float)System.Math.Tanh(mag / 4f);
            int i = Mathf.Clamp(Mathf.RoundToInt(v), 1, 127);
            return (byte)i;
        }

        void HandleStick() {
            Vector2 s = OVRInput.Get(_stickAxis, _controller);
            // Detect a discrete left/right flick.
            const float threshold = 0.65f;
            if (Mathf.Abs(_lastStick.x) < threshold && s.x > threshold)
                OnPaletteChanged?.Invoke(+1);
            else if (Mathf.Abs(_lastStick.x) < threshold && s.x < -threshold)
                OnPaletteChanged?.Invoke(-1);
            _lastStick = s;
        }
    }
}
