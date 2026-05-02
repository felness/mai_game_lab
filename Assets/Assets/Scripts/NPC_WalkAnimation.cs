using UnityEngine;

// Subtle procedural walk animation — bobs and tilts a "VisualPivot" child
// based on the NPC's current velocity.
[RequireComponent(typeof(Rigidbody))]
public class NPC_WalkAnimation : MonoBehaviour
{
    [SerializeField] private float bobFrequency  = 5.5f;
    [SerializeField] private float bobAmplitude  = 0.055f;
    [SerializeField] private float tiltAmplitude = 3.5f;
    [SerializeField] private float smoothing      = 8f;

    private Rigidbody  _rb;
    private Transform  _pivot;
    private float      _bobTimer;
    private float      _currentSpeed;

    private void Awake()
    {
        _rb    = GetComponent<Rigidbody>();
        _pivot = transform.Find("VisualPivot");
    }

    private void Update()
    {
        if (_pivot == null) return;

        float speed = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z).magnitude;
        _currentSpeed = Mathf.Lerp(_currentSpeed, speed, smoothing * Time.deltaTime);

        bool moving = _currentSpeed > 0.3f;
        if (moving) _bobTimer += Time.deltaTime * bobFrequency;

        float bob  = moving ? Mathf.Sin(_bobTimer * Mathf.PI * 2f) * bobAmplitude * (_currentSpeed / 5f) : 0f;
        float tiltZ = moving ? Mathf.Sin(_bobTimer * Mathf.PI * 2f) * tiltAmplitude * (_currentSpeed / 5f) : 0f;
        float tiltX = moving ? Mathf.Cos(_bobTimer * Mathf.PI)      * tiltAmplitude * 0.4f              : 0f;

        _pivot.localPosition = Vector3.Lerp(
            _pivot.localPosition,
            new Vector3(0f, bob, 0f),
            smoothing * Time.deltaTime
        );
        _pivot.localRotation = Quaternion.Lerp(
            _pivot.localRotation,
            Quaternion.Euler(tiltX, 0f, tiltZ),
            smoothing * Time.deltaTime
        );
    }
}
