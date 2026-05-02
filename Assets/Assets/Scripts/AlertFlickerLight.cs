using UnityEngine;

// Attach to any Light in the facility.
// Flickers and shifts to emergency red when global alert rises.
public class AlertFlickerLight : MonoBehaviour
{
    [SerializeField] private float alertThreshold = 0.55f;
    [SerializeField] private float flickerSpeed   = 12f;
    [SerializeField] private float flickerDepth   = 0.35f;

    private Light  _light;
    private Color  _baseColor;
    private float  _baseIntensity;
    private float  _noiseOffset;
    private static readonly Color EmergencyRed = new Color(1f, 0.08f, 0.04f);

    private void Awake()
    {
        _light         = GetComponent<Light>();
        _baseColor     = _light.color;
        _baseIntensity = _light.intensity;
        _noiseOffset   = Random.value * 100f;
    }

    private void Update()
    {
        if (_light == null) return;
        float alert = AggressionSystem.Instance?.GlobalAlert ?? 0f;

        if (alert < alertThreshold)
        {
            _light.color     = _baseColor;
            _light.intensity = _baseIntensity;
            return;
        }

        float t      = (alert - alertThreshold) / (1f - alertThreshold);
        float noise  = Mathf.PerlinNoise(Time.time * flickerSpeed + _noiseOffset, _noiseOffset) * 2f - 1f;
        float flicker = 1f - noise * flickerDepth * t;
        float hardOff = t > 0.85f && (Mathf.PerlinNoise(Time.time * 22f + _noiseOffset, 0f) > 0.85f) ? 0.05f : 1f;

        _light.color     = Color.Lerp(_baseColor, EmergencyRed, t * 0.7f);
        _light.intensity = _baseIntensity * flicker * hardOff;
    }
}
