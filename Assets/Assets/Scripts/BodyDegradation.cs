using UnityEngine;

[RequireComponent(typeof(NPCBody))]
public class BodyDegradation : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float tremorStartFraction = 0.30f;
    [SerializeField] private float damagedStartFraction = 0.62f;
    [SerializeField] private float totalDuration = 22f;

    [Header("Damaged Phase")]
    [SerializeField] private float moveDistanceDamageRate = 2f;

    private NPCBody   _body;
    private Transform _visualPivot;
    private float     _timer;
    private Vector3   _lastPosition;
    private float     _heartbeatTimer;

    public float Progress => _timer / totalDuration;
    public float TimeLeft => Mathf.Max(0f, totalDuration - _timer);

    private void OnEnable()
    {
        if (_body == null)        _body        = GetComponent<NPCBody>();
        if (_visualPivot == null) _visualPivot = transform.Find("VisualPivot") ?? transform;
    }

    public void ApplyExtraDegrade(float amount) => _timer += amount;

    public void ResetDegradation()
    {
        _timer        = 0f;
        _lastPosition = transform.position;
        if (_visualPivot) _visualPivot.localPosition = Vector3.zero;
        _body.Phase = NPCBody.DegradationPhase.Healthy;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        float p = Progress;

        if (p >= 1f)
        {
            Collapse();
            return;
        }

        if (p >= damagedStartFraction)
        {
            _body.Phase = NPCBody.DegradationPhase.Damaged;
            ApplyMovementDamage();
            ApplyTremor(0.055f + (p - damagedStartFraction) * 0.1f);
            _heartbeatTimer -= Time.deltaTime;
            if (_heartbeatTimer <= 0f)
            {
                _heartbeatTimer = Mathf.Lerp(0.9f, 0.4f, (p - damagedStartFraction) / 0.38f);
                ProceduralSFX.Play(ProceduralSFX.SoundType.Heartbeat, 0.28f);
            }
        }
        else if (p >= tremorStartFraction)
        {
            _body.Phase = NPCBody.DegradationPhase.Tremor;
            float intensity = (p - tremorStartFraction) / (damagedStartFraction - tremorStartFraction);
            ApplyTremor(0.012f + intensity * 0.03f);
        }
        else
        {
            _body.Phase = NPCBody.DegradationPhase.Healthy;
        }

        _lastPosition = transform.position;
    }

    private void ApplyTremor(float magnitude)
    {
        if (_visualPivot == null) return;
        Vector3 noise = new Vector3(
            Mathf.PerlinNoise(_timer * 18f, 0f) - 0.5f,
            (Mathf.PerlinNoise(0f, _timer * 18f) - 0.5f) * 0.35f,
            Mathf.PerlinNoise(_timer * 18f, _timer * 18f) - 0.5f
        ) * magnitude;
        _visualPivot.localPosition = noise;
    }

    private void ApplyMovementDamage()
    {
        float moved = Vector3.Distance(transform.position, _lastPosition);
        if (moved > 0.001f)
            _body.TakeDamage(moved * moveDistanceDamageRate);
    }

    private void Collapse()
    {
        _body.Phase = NPCBody.DegradationPhase.Collapse;
        ProceduralSFX.Play(ProceduralSFX.SoundType.Collapse);
        ScreenEffects.Flash(new Color(1f, 0.2f, 0.05f), 0.7f, 3f);
        if (ParasiteController.Instance?.IsPossessing == true)
        {
            Vector3 exitPos = transform.position;
            _body.OnReleased();
            ParasiteController.Instance.ExitPossessionForced(exitPos);  // grace period on forced collapse
        }
        _body.TakeDamage(9999f);  // IsPossessed now false → Die() won't double-exit
    }
}
