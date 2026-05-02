using UnityEngine;

// Facility ambient drone — one AudioSource, one OnAudioFilterRead synthesis.
// Simple and reliable: just the atmospheric hum.
public class ProceduralAmbience : MonoBehaviour
{
    private AudioSource _src;
    private float _phase;
    private float _sampleDt = 1f / 48000f;
    private uint _noiseState = 0x12345678u;

    // FM oscillator parameters
    private const float CarrierFreq  = 55f;   // A1
    private const float ModFreq      = 0.22f;  // slow wobble rate
    private const float ModDepth     = 6f;     // Hz modulation depth
    private const float HarmRatio    = 2.01f;  // slight detuned harmonic

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Object.FindFirstObjectByType<ProceduralAmbience>() == null)
            new GameObject("[ProceduralAmbience]").AddComponent<ProceduralAmbience>();
    }

    private void Awake()
    {
        int sr   = AudioSettings.outputSampleRate;
        _sampleDt = 1f / Mathf.Max(1, sr);
        var clip = AudioClip.Create("Ambient", sr * 2, 1, sr, true,
            pcmData =>
            {
                // streaming callback — audio is generated in OnAudioFilterRead instead
                for (int i = 0; i < pcmData.Length; i++) pcmData[i] = 0f;
            });

        _src              = gameObject.AddComponent<AudioSource>();
        _src.clip         = clip;
        _src.loop         = true;
        _src.spatialBlend = 0f;
        _src.volume       = 0.18f;
        _src.Play();
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        float dt = _sampleDt;

        for (int i = 0; i < data.Length; i += channels)
        {
            float t    = _phase * dt;
            float mod  = Mathf.Sin(t * ModFreq  * Mathf.PI * 2f) * ModDepth;
            float freq = CarrierFreq + mod;

            float s =  Mathf.Sin(_phase * freq        * dt * Mathf.PI * 2f) * 0.45f
                     + Mathf.Sin(_phase * freq * HarmRatio * dt * Mathf.PI * 2f) * 0.18f
                     + Mathf.Sin(_phase * freq * 3f    * dt * Mathf.PI * 2f) * 0.07f
                     + (NextNoiseSample() * 2f - 1f) * 0.015f; // subtle noise floor

            s *= 0.22f;
            for (int c = 0; c < channels; c++) data[i + c] += s;
            _phase++;
        }
    }

    // Thread-safe PRNG for audio thread (avoids UnityEngine.Random in callback).
    private float NextNoiseSample()
    {
        _noiseState = 1664525u * _noiseState + 1013904223u;
        return (_noiseState & 0x00FFFFFFu) / 16777215f;
    }
}
