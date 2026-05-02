using UnityEngine;

// One-shot synthesized sound effects — no audio files needed.
// Spawns a temporary GameObject per sound, destroys it when done.
public class ProceduralSFX : MonoBehaviour
{
    public enum SoundType { PossessionIn, PossessionOut, Alert, Collapse, Footstep, Distraction, Heartbeat }

    public SoundType soundType;

    private AudioSource _src;
    private float _phase;
    private float _time;
    private float _duration;
    private bool  _playing;
    private float _sampleDt = 1f / 48000f;
    private uint _noiseState = 0xA341316Cu;

    // ── Static spawn helpers ──────────────────────────────────────────

    public static void Play(SoundType type, float volume = 0.6f)
    {
        var go  = new GameObject($"[SFX_{type}]");
        var src = go.AddComponent<AudioSource>();
        src.spatialBlend = 0f;
        src.volume = volume;
        var s = go.AddComponent<ProceduralSFX>();
        s.soundType = type;
        s._src = src;
        s.BeginPlay();
    }

    // ── Lifecycle ────────────────────────────────────────────────────

    private void BeginPlay()
    {
        _duration = DurationOf(soundType);
        _playing  = true;
        int sr    = AudioSettings.outputSampleRate;
        _sampleDt = 1f / Mathf.Max(1, sr);
        var clip  = AudioClip.Create("sfx", sr * 2, 1, sr, true);
        _src.clip = clip;
        _src.Play();
        Destroy(gameObject, _duration + 0.2f);
    }

    private void Update()
    {
        _time += Time.deltaTime;
        if (_time >= _duration && _playing)
        {
            _playing = false;
            _src.Stop();
        }
    }

    // ── DSP synthesis ────────────────────────────────────────────────

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (!_playing) return;
        float dt = _sampleDt;

        for (int i = 0; i < data.Length; i += channels)
        {
            float t = _phase * dt;
            float env = Envelope(t, _duration);
            float sample = 0f;

            switch (soundType)
            {
                case SoundType.PossessionIn:
                {
                    float freq = Mathf.Lerp(280f, 1400f, t / _duration);
                    sample = Mathf.Sin(_phase * freq * 2f * Mathf.PI * dt)
                           + Mathf.Sin(_phase * freq * 1.5f * 2f * Mathf.PI * dt) * 0.3f;
                    sample *= env * 0.5f;
                    break;
                }
                case SoundType.PossessionOut:
                {
                    float freq = Mathf.Lerp(1200f, 220f, t / _duration);
                    sample = Mathf.Sin(_phase * freq * 2f * Mathf.PI * dt) * 0.6f
                           + (NextNoiseSample() * 2f - 1f) * 0.08f;
                    sample *= env * 0.45f;
                    break;
                }
                case SoundType.Alert:
                {
                    float buzz = Mathf.Sin(_phase * 680f * 2f * Mathf.PI * dt);
                    float noise = (NextNoiseSample() * 2f - 1f);
                    float pulse = Mathf.Round(t * 8f) % 2 == 0 ? 1f : 0.4f;
                    sample = (buzz * 0.7f + noise * 0.3f) * pulse * env * 0.55f;
                    break;
                }
                case SoundType.Collapse:
                {
                    float noise = (NextNoiseSample() * 2f - 1f);
                    float rumble = Mathf.Sin(_phase * 48f * 2f * Mathf.PI * dt);
                    sample = (noise * 0.8f + rumble * 0.3f) * env * 0.6f;
                    break;
                }
                case SoundType.Footstep:
                {
                    float click = Mathf.Sin(_phase * 220f * 2f * Mathf.PI * dt);
                    sample = click * Mathf.Exp(-t * 35f) * 0.55f;
                    break;
                }
                case SoundType.Distraction:
                {
                    float pingFreq = 900f * Mathf.Exp(-t * 1.5f);
                    sample = Mathf.Sin(_phase * pingFreq * 2f * Mathf.PI * dt) * env * 0.5f;
                    break;
                }
                case SoundType.Heartbeat:
                {
                    float beat = Mathf.Max(0f, 1f - t * 12f);
                    float beat2 = Mathf.Max(0f, 1f - Mathf.Max(0f, t - 0.12f) * 14f);
                    sample = (Mathf.Sin(_phase * 55f * 2f * Mathf.PI * dt) * beat
                            + Mathf.Sin(_phase * 45f * 2f * Mathf.PI * dt) * beat2) * 0.65f;
                    break;
                }
            }

            for (int c = 0; c < channels; c++) data[i + c] = Mathf.Clamp(sample, -1f, 1f);
            _phase++;
        }
    }

    // Thread-safe PRNG for audio thread (avoids UnityEngine.Random in callback).
    private float NextNoiseSample()
    {
        _noiseState = 1664525u * _noiseState + 1013904223u;
        return (_noiseState & 0x00FFFFFFu) / 16777215f;
    }

    private float Envelope(float t, float dur)
    {
        float attack  = Mathf.Clamp01(t / 0.01f);
        float release = Mathf.Clamp01((dur - t) / 0.05f);
        return attack * release;
    }

    private float DurationOf(SoundType t) => t switch
    {
        SoundType.PossessionIn  => 0.38f,
        SoundType.PossessionOut => 0.30f,
        SoundType.Alert         => 0.55f,
        SoundType.Collapse      => 0.65f,
        SoundType.Footstep      => 0.08f,
        SoundType.Distraction   => 0.45f,
        SoundType.Heartbeat     => 0.42f,
        _                       => 0.3f
    };
}
