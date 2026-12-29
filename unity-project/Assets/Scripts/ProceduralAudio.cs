using UnityEngine;

namespace ApexRush
{
    /// <summary>
    /// Procedural Web/Mobile-friendly Unity audio synthesizer (no external WAV files required).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralAudio : MonoBehaviour
    {
        public float speedRatio;
        public float driftAmount;
        public bool nitroActive;
        public bool engineActive;

        float phase1, phase2, sampleRate = 48000f;
        readonly System.Random rng = new System.Random();

        void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate;
            var src = GetComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 0f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (!engineActive)
            {
                System.Array.Clear(data, 0, data.Length);
                return;
            }
            float gear = (speedRatio * 4.2f) % 1f;
            float freq = 62f + speedRatio * 95f + gear * 42f + (nitroActive ? 36f : 0f);
            float inc1 = freq / sampleRate;
            float inc2 = (freq * 1.498f) / sampleRate;
            float gain = 0.08f + speedRatio * 0.07f + (nitroActive ? 0.04f : 0f);

            for (int i = 0; i < data.Length; i += channels)
            {
                phase1 = (phase1 + inc1) % 1f;
                phase2 = (phase2 + inc2) % 1f;
                float saw = phase1 * 2f - 1f;
                float sq = phase2 < 0.5f ? 0.6f : -0.6f;
                float screech = ((float)rng.NextDouble() * 2f - 1f) * driftAmount * 0.14f;
                float s = (saw * 0.6f + sq * 0.4f) * gain + screech;
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
    }
}
