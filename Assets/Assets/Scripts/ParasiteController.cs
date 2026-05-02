using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class ParasiteController : MonoBehaviour
{
    public static ParasiteController Instance { get; private set; }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;

    [Header("Vulnerability")]
    [SerializeField] private float vulnerabilityDuration = 4f;
    [SerializeField] private float maxHealth = 40f;
    [SerializeField] private float vulnerablePassiveDamage = 4f;

    private Rigidbody _rb;
    private Renderer[] _renderers;
    private Collider _collider;
    private float _currentHealth;
    private float _vulnerableUntil;
    private float _gracePeriodUntil;  // brief NPC-attack immunity after forced body death

    public bool IsPossessing { get; private set; }
    public NPCBody PossessedBody { get; private set; }
    public bool HasPossessedBody => IsPossessing && PossessedBody != null;
    public Transform PossessedBodyTransform => HasPossessedBody ? PossessedBody.transform : null;
    public Vector3 ActivePosition => HasPossessedBody ? PossessedBody.transform.position : transform.position;
    public bool IsVulnerable => !IsPossessing && Time.time < _vulnerableUntil;
    public bool InGracePeriod => Time.time < _gracePeriodUntil;
    public float VulnerabilityTimeLeft => Mathf.Max(0f, _vulnerableUntil - Time.time);
    public float HealthFraction => _currentHealth / maxHealth;
    public bool IsAlive => _currentHealth > 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _rb = GetComponent<Rigidbody>();
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        _rb.useGravity = false;

        _collider = GetComponent<Collider>();
        _currentHealth = maxHealth;
    }

    private void Start()
    {
        // Visuals are built in HostVisualDetail.Start(); cache renderers here
        _renderers = GetComponentsInChildren<Renderer>();
    }

    private void FixedUpdate()
    {
        if (IsPossessing)
        {
            SyncToPossessedBody();
            return;
        }
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;

        var kb = Keyboard.current;
        float x = (kb?.dKey.isPressed == true ? 1f : 0f) - (kb?.aKey.isPressed == true ? 1f : 0f);
        float z = (kb?.wKey.isPressed == true ? 1f : 0f) - (kb?.sKey.isPressed == true ? 1f : 0f);
        Vector3 vel = new Vector3(x, 0f, z).normalized * moveSpeed;
        _rb.linearVelocity = new Vector3(vel.x, _rb.linearVelocity.y, vel.z);

        if (vel.sqrMagnitude > 0.01f)
            transform.forward = Vector3.Lerp(transform.forward, new Vector3(x, 0f, z).normalized, 15f * Time.fixedDeltaTime);
    }

    private void Update()
    {
        if (IsPossessing)
        {
            SyncToPossessedBody();
            return;
        }
        if (IsPossessing || !IsVulnerable) return;
        TakeDamage(vulnerablePassiveDamage * Time.deltaTime);
    }

    public void BeginPossession(NPCBody body)
    {
        if (body == null || body.CurrentHealth <= 0f) return;
        if (PossessedBody != null && PossessedBody != body && PossessedBody.IsPossessed)
            PossessedBody.OnReleased();
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>();

        IsPossessing = true;
        PossessedBody = body;
        _rb.linearVelocity = Vector3.zero;
        foreach (var r in _renderers) r.enabled = false;
        if (_collider) _collider.enabled = false;
        transform.position = body.transform.position;
    }

    public bool TransferPossession(NPCBody newBody)
    {
        if (newBody == null || newBody.CurrentHealth <= 0f || newBody.IsPossessed) return false;

        var oldBody = PossessedBody;
        if (oldBody == newBody) return false;

        if (oldBody != null && oldBody.IsPossessed)
            oldBody.OnReleased();

        BeginPossession(newBody);
        newBody.OnPossessed();
        SyncToPossessedBody();
        return HasPossessedBody && PossessedBody == newBody;
    }

    public void ExitPossession(Vector3 position)
    {
        Vector3 exitPosition = ResolveExitPosition(position);
        if (PossessedBody != null && PossessedBody.IsPossessed)
            PossessedBody.OnReleased();
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>();

        IsPossessing = false;
        PossessedBody = null;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        transform.position = exitPosition;
        foreach (var r in _renderers) r.enabled = true;
        if (_collider) _collider.enabled = true;
        _vulnerableUntil = Time.time + vulnerabilityDuration;
    }

    // Called when the host body is killed — grants 0.9s where guards can't land the killing blow
    public void ExitPossessionForced(Vector3 position)
    {
        ExitPossession(position);
        _gracePeriodUntil = Time.time + 0.9f;
        ScreenEffects.Flash(new Color(1f, 0.3f, 0.1f), 0.5f, 3f);
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive) return;
        _currentHealth = Mathf.Max(0f, _currentHealth - damage);
        if (_currentHealth <= 0f)
            GameStateManager.Instance?.TriggerGameOver("Паразит уничтожен");
    }

    private void SyncToPossessedBody()
    {
        if (PossessedBody == null)
        {
            ExitPossession(transform.position);
            return;
        }
        transform.position = PossessedBody.transform.position;
        transform.rotation = PossessedBody.transform.rotation;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
    }

    private Vector3 ResolveExitPosition(Vector3 requestedPosition)
    {
        Vector3 basePosition = PossessedBody != null ? PossessedBody.transform.position : requestedPosition;
        basePosition.y = Mathf.Max(basePosition.y, 1f);
        return basePosition;
    }
}
