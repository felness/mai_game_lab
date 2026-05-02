using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(NPCBody))]
public class PossessedBodyController : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float attackCooldown  = 1.2f;
    [SerializeField] private float bulletRange     = 14f;
    [SerializeField] private float bulletDamageAmp = 1.5f;

    [Header("Sprint")]
    [SerializeField] private float sprintMultiplier       = 1.65f;
    [SerializeField] private float sprintDegradationScale = 2.8f;

    private Rigidbody _rb;
    private NPCBody _body;
    private BodyDegradation _degradation;
    private float _nextAttackTime;
    private float _sprintNoiseTimer;
    private bool _isSprinting;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _body = GetComponent<NPCBody>();
        _degradation = GetComponent<BodyDegradation>();
    }

    private void OnEnable()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        if (_body == null) _body = GetComponent<NPCBody>();
        if (_degradation == null) _degradation = GetComponent<BodyDegradation>();

        _rb.isKinematic = false;
        _rb.useGravity = false;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.constraints = RigidbodyConstraints.FreezeRotation;
        _isSprinting = false;
        _sprintNoiseTimer = 0f;
    }

    private void OnDisable()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
        _isSprinting = false;
        _sprintNoiseTimer = 0f;
    }

    private void FixedUpdate()
    {
        if (_body == null) _body = GetComponent<NPCBody>();
        if (_body == null || !_body.IsPossessed || GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing)
        {
            _rb.linearVelocity = Vector3.zero;
            _isSprinting = false;
            return;
        }

        var kb = Keyboard.current;
        float x = (kb?.dKey.isPressed == true ? 1f : 0f) - (kb?.aKey.isPressed == true ? 1f : 0f);
        float z = (kb?.wKey.isPressed == true ? 1f : 0f) - (kb?.sKey.isPressed == true ? 1f : 0f);

        _isSprinting = kb?.leftShiftKey.isPressed == true && (x != 0f || z != 0f);

        float speed = _body.moveSpeed * _body.MoveSpeedMultiplier;
        if (_isSprinting) speed *= sprintMultiplier;

        Vector3 vel = new Vector3(x, 0f, z).normalized * speed;
        _rb.linearVelocity = new Vector3(vel.x, 0f, vel.z);

        if (vel.sqrMagnitude > 0.01f)
            transform.forward = Vector3.Lerp(transform.forward, new Vector3(x, 0f, z).normalized, 14f * Time.fixedDeltaTime);
    }

    private void Update()
    {
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;
        if (_body == null) _body = GetComponent<NPCBody>();
        if (_body == null || !_body.IsPossessed) return;

        if (_isSprinting && _degradation != null)
        {
            _degradation.ApplyExtraDegrade(sprintDegradationScale * Time.deltaTime);
            _sprintNoiseTimer -= Time.deltaTime;
            if (_sprintNoiseTimer <= 0f)
            {
                _sprintNoiseTimer = 0.85f;
                AggressionSystem.Instance?.NotifyAggression(transform.position, 5f, 0.03f);
            }
        }
        else
        {
            _sprintNoiseTimer = 0f;
        }

        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            TryAttack();

        if (Keyboard.current?.fKey.wasPressedThisFrame == true && _body.bodyClass == NPCBody.BodyClass.Guard)
            TryDisableNearbyCamera();
    }

    private void TryAttack()
    {
        if (_body.bodyClass == NPCBody.BodyClass.Scientist) return;
        if (Time.time < _nextAttackTime) return;
        _nextAttackTime = Time.time + attackCooldown;

        AutoAimToNearestTarget();

        AggressionSystem.Instance?.NotifyAggression(transform.position, 12f, 0.35f);
        ProceduralSFX.Play(ProceduralSFX.SoundType.Alert);
        ScreenEffects.Flash(new Color(1f, 0.7f, 0.2f), 0.12f, 10f);

        var bulletGO = new GameObject("GuardBullet");
        bulletGO.transform.position = transform.position + transform.forward * 0.6f + Vector3.up * 0.4f;
        bulletGO.transform.rotation = transform.rotation;
        var bullet = bulletGO.AddComponent<GuardBullet>();
        bullet.Init(_body.attackDamage * bulletDamageAmp, bulletRange, gameObject);

        StartCoroutine(MuzzleRecoil());
    }

    private void AutoAimToNearestTarget()
    {
        float bestDot = 0.25f;
        Vector3 bestDir = Vector3.zero;

        foreach (var npc in Object.FindObjectsByType<NPCBody>(FindObjectsSortMode.None))
        {
            if (npc.IsPossessed || npc.gameObject == gameObject) continue;
            Vector3 toTarget = npc.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > bulletRange) continue;
            float dot = Vector3.Dot(transform.forward, toTarget.normalized);
            if (dot > bestDot) { bestDot = dot; bestDir = toTarget.normalized; }
        }

        var parasite = ParasiteController.Instance;
        if (parasite != null && !parasite.IsPossessing)
        {
            Vector3 toP = parasite.transform.position - transform.position;
            toP.y = 0f;
            if (toP.magnitude <= bulletRange)
            {
                float dot = Vector3.Dot(transform.forward, toP.normalized);
                if (dot > bestDot) { bestDot = dot; bestDir = toP.normalized; }
            }
        }

        if (bestDir != Vector3.zero)
            transform.forward = bestDir;
    }

    private void TryDisableNearbyCamera()
    {
        float range = 3.5f;
        SecurityCamera nearest = null;
        float bestDist = range;
        foreach (var cam in Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(transform.position, cam.transform.position);
            if (d < bestDist) { bestDist = d; nearest = cam; }
        }
        if (nearest != null)
            nearest.DisableTemporarily();
        else
            GameUI.Instance?.ShowZoneWarning("Нет камеры в зоне досягаемости (3.5u)");
    }

    private System.Collections.IEnumerator MuzzleRecoil()
    {
        var pivot = transform.Find("VisualPivot") ?? transform;
        pivot.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        yield return new WaitForSeconds(0.05f);
        pivot.localRotation = Quaternion.identity;
    }

    public bool IsSprinting => _isSprinting;
    public float AttackCooldownRemaining => Mathf.Max(0f, _nextAttackTime - Time.time);
}
