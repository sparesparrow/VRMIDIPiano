using System.Collections.Generic;
using UnityEngine;

namespace VRMIDIPiano
{
    /// <summary>
    /// Quest-safe cymatics-inspired visualizer. Hook VRPianoController.OnNoteOn to TriggerNoteOn.
    /// </summary>
    public sealed class ResonantPianoVisualizer : MonoBehaviour
    {
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        [SerializeField] private GameObject wavefrontPrefab;
        [SerializeField] private int poolSize = 16;
        [SerializeField] private float baseScale = 0.12f;
        [SerializeField] private float scalePerVelocity = 0.006f;
        [SerializeField] private float lifetimeSeconds = 1.8f;
        [SerializeField] private Gradient colorByPitch;

        private readonly List<Wavefront> wavefronts = new List<Wavefront>();
        private MaterialPropertyBlock propertyBlock;
        private int nextIndex;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            if (colorByPitch == null || colorByPitch.colorKeys.Length == 0)
            {
                colorByPitch = new Gradient();
                colorByPitch.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.0f, 0.84f, 1.0f), 0.0f),
                        new GradientColorKey(new Color(0.77f, 0.58f, 0.23f), 0.5f),
                        new GradientColorKey(new Color(0.95f, 0.04f, 0.29f), 1.0f),
                    },
                    new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.1f), new GradientAlphaKey(0.0f, 1.0f) });
            }

            BuildPool();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < wavefronts.Count; i++)
            {
                Wavefront wavefront = wavefronts[i];
                if (!wavefront.Root.activeSelf)
                {
                    continue;
                }

                wavefront.Age += dt;
                float t = Mathf.Clamp01(wavefront.Age / lifetimeSeconds);
                float scale = Mathf.Lerp(wavefront.StartScale, wavefront.StartScale * 4.0f, t);
                wavefront.Root.transform.localScale = new Vector3(scale, 0.01f, scale);

                Color color = wavefront.Color;
                color.a = 1.0f - t;
                ApplyColor(wavefront.Renderer, color);

                if (t >= 1.0f)
                {
                    wavefront.Root.SetActive(false);
                }
            }
        }

        public void TriggerNoteOn(int midiNote, int velocity)
        {
            if (wavefronts.Count == 0)
            {
                return;
            }

            Wavefront wavefront = wavefronts[nextIndex];
            nextIndex = (nextIndex + 1) % wavefronts.Count;
            float pitchT = Mathf.InverseLerp(MIDIProtocol.LowestPianoNote, MIDIProtocol.HighestPianoNote, midiNote);
            float startScale = baseScale + Mathf.Clamp(velocity, 1, 127) * scalePerVelocity;

            wavefront.Age = 0.0f;
            wavefront.StartScale = startScale;
            wavefront.Color = colorByPitch.Evaluate(pitchT);
            wavefront.Root.transform.localPosition = PitchToLocalPosition(pitchT);
            wavefront.Root.transform.localScale = new Vector3(startScale, 0.01f, startScale);
            wavefront.Root.SetActive(true);
            ApplyColor(wavefront.Renderer, wavefront.Color);
        }

        public void TriggerNoteOff(int midiNote)
        {
            // Reserved for future release ripples. Keeping this method makes UnityEvent wiring easy.
        }

        private void BuildPool()
        {
            if (wavefrontPrefab == null)
            {
                wavefrontPrefab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wavefrontPrefab.name = "GeneratedWavefrontPrefab";
                wavefrontPrefab.transform.SetParent(transform, false);
                wavefrontPrefab.SetActive(false);
            }

            for (int i = 0; i < poolSize; i++)
            {
                GameObject root = Instantiate(wavefrontPrefab, transform);
                root.name = "Wavefront_" + i;
                root.SetActive(false);
                Renderer renderer = root.GetComponentInChildren<Renderer>();
                wavefronts.Add(new Wavefront(root, renderer));
            }
        }

        private Vector3 PitchToLocalPosition(float pitchT)
        {
            return new Vector3(Mathf.Lerp(-1.5f, 1.5f, pitchT), 0.02f, 0.55f);
        }

        private void ApplyColor(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorProperty, color);
            renderer.SetPropertyBlock(propertyBlock);
        }

        private sealed class Wavefront
        {
            public Wavefront(GameObject root, Renderer renderer)
            {
                Root = root;
                Renderer = renderer;
            }

            public GameObject Root { get; private set; }
            public Renderer Renderer { get; private set; }
            public float Age { get; set; }
            public float StartScale { get; set; }
            public Color Color { get; set; }
        }
    }
}