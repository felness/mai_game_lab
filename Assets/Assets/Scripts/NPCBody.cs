using UnityEngine;

public class NPCBody : MonoBehaviour
{
    public enum BodyClass { Guard, Scientist }
    public enum DegradationPhase { Healthy, Tremor, Damaged, Collapse }

    [Header("Identity")]
    [SerializeField] public BodyClass bodyClass = BodyClass.Guard;
    [SerializeField] private float maxHealth = 100f;

    [Header("Combat")]
    [SerializeField] public float attackDamage = 25f;
    [SerializeField] public float moveSpeed = 5f;

    public bool IsPossessed { get; private set; }
    public DegradationPhase Phase { get; set; }
    public float HealthFraction => _health / maxHealth;
    public float CurrentHealth => _health;
    public float MoveSpeedMultiplier => Phase == DegradationPhase.Damaged ? 0.45f : 1f;

    private float _health;
    private NPC_AI _ai;
    private PossessedBodyController _possessedCtrl;
    private BodyDegradation _degradation;
    private NPC_WalkAnimation _walkAnim;

    private void Awake()
    {
        _health = maxHealth;
        // Safe because FacilityEnvironment adds NPCBody last in SpawnNPC.
        _ai          = GetComponent<NPC_AI>();
        _possessedCtrl = GetComponent<PossessedBodyController>();
        _degradation = GetComponent<BodyDegradation>();
        _walkAnim    = GetComponent<NPC_WalkAnimation>();
    }

    public void OnPossessed()
    {
        if (_health <= 0f) return;
        CacheSiblingComponents();

        IsPossessed = true;
        Phase = DegradationPhase.Healthy;
        if (_ai) _ai.enabled = false;
        if (_walkAnim) _walkAnim.enabled = false;
        // Do NOT touch the Rigidbody here — every rb change wakes it, firing OnTriggerEnter
        // for any zone the body is inside. PossessedBodyController.OnEnable() handles it
        // in a single consolidated step to minimise spurious trigger re-fires.
        if (_possessedCtrl) _possessedCtrl.enabled = true;
        if (_degradation) { _degradation.enabled = true; _degradation.ResetDegradation(); }
    }

    public void OnReleased()
    {
        CacheSiblingComponents();

        IsPossessed = false;
        if (_possessedCtrl) _possessedCtrl.enabled = false;
        if (_degradation) _degradation.enabled = false;
        Phase = DegradationPhase.Healthy;
        if (_health > 0f && _ai) _ai.enabled = true;
        if (_health > 0f && _walkAnim) _walkAnim.enabled = true;
        // Restore NPC-appropriate constraints (AI rotates via transform.forward, so only freeze X/Z tilt)
        var rb = GetComponent<Rigidbody>();
        if (rb)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        var pivot = transform.Find("VisualPivot");
        if (pivot) pivot.localPosition = Vector3.zero;
    }

    public void TakeDamage(float damage)
    {
        if (_health <= 0f) return;
        // Parasite reinforces the host body — 35% damage reduction while possessed
        float actual = IsPossessed ? damage * 0.65f : damage;
        _health = Mathf.Max(0f, _health - actual);
        StartCoroutine(FlashRoutine());
        if (_health <= 0f) Die();
    }

    private void Die()
    {
        if (IsPossessed)
        {
            Vector3 exitPos = transform.position;
            var rb = GetComponent<Rigidbody>();
            if (rb) rb.linearVelocity = Vector3.zero;
            OnReleased();
            // ExitPossessionForced grants a brief grace period so guards can't instantly kill the parasite
            ParasiteController.Instance?.ExitPossessionForced(exitPos);
        }
        AggressionSystem.Instance?.NotifyBodyDestroyed(transform.position);
        Destroy(gameObject, 0.05f);
    }

    private System.Collections.IEnumerator FlashRoutine()
    {
        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            if (r.material.HasProperty("_EmissionColor"))
                r.material.SetColor("_EmissionColor", Color.white * 3f);
        }
        yield return new WaitForSeconds(0.08f);
        foreach (var r in renderers)
        {
            if (r.material.HasProperty("_EmissionColor"))
                r.material.SetColor("_EmissionColor", Color.black);
        }
    }

    private void CacheSiblingComponents()
    {
        if (_ai == null) _ai = GetComponent<NPC_AI>();
        if (_possessedCtrl == null) _possessedCtrl = GetComponent<PossessedBodyController>();
        if (_degradation == null) _degradation = GetComponent<BodyDegradation>();
        if (_walkAnim == null) _walkAnim = GetComponent<NPC_WalkAnimation>();
    }
}
