using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(NPCBody))]
public class NPC_AI : MonoBehaviour
{
    public enum AIState { Patrol, Suspicious, Investigate, Alert, Attack }

    [Header("Patrol")]
    [SerializeField] private float patrolSpeed         = 2.2f;
    [SerializeField] private float patrolRadius        = 6f;
    [SerializeField] private float waypointReachedDist = 0.7f;

    [Header("Detection")]
    [SerializeField] private float sightRange         = 7f;
    [SerializeField] private float peripheralRange    = 4f;
    [SerializeField] private float chaseSpeed         = 4.8f;
    [SerializeField] private float attackRange        = 1.8f;
    [SerializeField] private float attackCooldown     = 1.8f;

    [Header("State Timers")]
    [SerializeField] private float suspiciousDuration  = 3.5f;
    [SerializeField] private float investigateDuration = 4f;

    private Rigidbody _rb;
    private NPCBody   _body;
    private AIState   _state = AIState.Patrol;
    private Transform _aggroTarget;
    private Vector3   _patrolOrigin;
    private Vector3   _waypoint;
    private Vector3   _lastKnownPos;
    private float     _stateTimer;
    private float     _nextAttackTime;
    private float     _stepTimer;
    private float     _stepInterval = 0.38f;

    public AIState CurrentState => _state;

    // ── Lifecycle ────────────────────────────────────────────────────

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        _body = GetComponent<NPCBody>();
        _patrolOrigin = transform.position;
        PickWaypoint();
    }

    private void Update()
    {
        if (_body.IsPossessed)
        {
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            return;
        }

        AutoScan();
        _stateTimer -= Time.deltaTime;

        switch (_state)
        {
            case AIState.Patrol:      UpdatePatrol();      break;
            case AIState.Suspicious:  UpdateSuspicious();  break;
            case AIState.Investigate: UpdateInvestigate(); break;
            case AIState.Alert:       UpdateAlert();       break;
            case AIState.Attack:      UpdateAttack();      break;
        }

        UpdateFootsteps();
    }

    // ── Auto-scanning ────────────────────────────────────────────────

    private void AutoScan()
    {
        var parasite = ParasiteController.Instance;
        if (parasite == null) return;

        // 1. Detect bare vulnerable parasite
        if (!parasite.IsPossessing && parasite.IsVulnerable)
        {
            float d = Vector3.Distance(transform.position, parasite.transform.position);
            if (d < peripheralRange)
            {
                _lastKnownPos = parasite.transform.position;
                SetState(AIState.Alert, parasite.transform);
            }
            else if (d < sightRange && _state == AIState.Patrol)
            {
                _lastKnownPos = parasite.transform.position;
                SetState(AIState.Suspicious, null);
            }
        }

        // 2. Alert propagation — if already in Alert state, keep target fresh
        if (_state == AIState.Alert && _aggroTarget != null)
            _lastKnownPos = _aggroTarget.position;
    }

    // ── States ───────────────────────────────────────────────────────

    private void UpdatePatrol()
    {
        MoveTo(_waypoint, patrolSpeed);
        if (Vector3.Distance(transform.position, _waypoint) < waypointReachedDist)
            PickWaypoint();
    }

    private void UpdateSuspicious()
    {
        // Slow creep toward suspect position, look around
        MoveTo(_lastKnownPos, patrolSpeed * 0.65f);
        transform.Rotate(0f, Mathf.Sin(Time.time * 3f) * 45f * Time.deltaTime, 0f);

        if (_stateTimer <= 0f)
        {
            // Nothing confirmed — investigate the spot
            SetState(AIState.Investigate, null);
        }

        // Confirm threat: if we can clearly see the parasite now
        var parasite = ParasiteController.Instance;
        if (parasite != null && !parasite.IsPossessing && parasite.IsVulnerable)
        {
            float d = Vector3.Distance(transform.position, parasite.transform.position);
            if (d < sightRange)
            {
                SetState(AIState.Alert, parasite.transform);
            }
        }
    }

    private void UpdateInvestigate()
    {
        MoveTo(_lastKnownPos, patrolSpeed * 0.8f);
        if (Vector3.Distance(transform.position, _lastKnownPos) < 1f)
        {
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            // look around
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            if (_stateTimer <= 0f)
                SetState(AIState.Patrol, null);
        }
    }

    private void UpdateAlert()
    {
        if (_aggroTarget == null) { SetState(AIState.Investigate, null); return; }

        bool  targetValid = IsTargetValid(_aggroTarget);
        float dist        = Vector3.Distance(transform.position, _aggroTarget.position);

        // Lose the target if it's no longer valid or escaped past sight range
        if (!targetValid || dist > sightRange * 1.5f)
        {
            if (_stateTimer <= 0f) SetState(AIState.Investigate, null);
            return;
        }

        _stateTimer   = 3f;
        _lastKnownPos = _aggroTarget.position;

        if (dist <= attackRange)
            SetState(AIState.Attack, _aggroTarget);
        else
            MoveTo(_aggroTarget.position, chaseSpeed);
    }

    private void UpdateAttack()
    {
        if (_aggroTarget == null) { SetState(AIState.Patrol, null); return; }

        FaceTarget(_aggroTarget.position);
        _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);

        float dist = Vector3.Distance(transform.position, _aggroTarget.position);
        if (dist > attackRange * 1.5f) { SetState(AIState.Alert, _aggroTarget); return; }

        if (Time.time >= _nextAttackTime)
        {
            _nextAttackTime = Time.time + attackCooldown;
            DealDamage();
        }
    }

    // ── Public setters (called by AggressionSystem / DistractionAbility) ──

    public void SetAggro(Transform target)
    {
        if (target == null || _body.IsPossessed) return;
        _lastKnownPos = target.position;
        SetState(AIState.Alert, target);
    }

    public void HearNoise(Vector3 position, float confidence)
    {
        if (_body.IsPossessed) return;
        _lastKnownPos = position;
        if (confidence >= 0.7f || _state == AIState.Suspicious)
            SetState(AIState.Alert, null);
        else if (_state == AIState.Patrol)
            SetState(AIState.Suspicious, null);
    }

    public void InvestigatePosition(Vector3 pos)
    {
        if (_body.IsPossessed) return;
        _lastKnownPos = pos;
        if (_state == AIState.Patrol || _state == AIState.Suspicious)
            SetState(AIState.Investigate, null);
    }

    // ── Helpers ──────────────────────────────────────────────────────

    private void SetState(AIState newState, Transform target)
    {
        _state       = newState;
        _aggroTarget = target;
        _stateTimer  = newState switch
        {
            AIState.Suspicious  => suspiciousDuration,
            AIState.Investigate => investigateDuration,
            AIState.Alert       => 3f,
            _                   => 0f
        };
        if (newState == AIState.Patrol) PickWaypoint();
    }

    private bool IsTargetValid(Transform t)
    {
        if (t == null) return false;
        var body = t.GetComponent<NPCBody>();
        if (body != null) return body.IsPossessed; // body is valid target only when possessed
        var parasite = t.GetComponent<ParasiteController>();
        return parasite != null && !parasite.IsPossessing && parasite.IsVulnerable;
    }

    private void DealDamage()
    {
        if (_aggroTarget == null) return;
        var body = _aggroTarget.GetComponent<NPCBody>();
        if (body != null) { body.TakeDamage(_body.attackDamage); return; }
        var parasite = _aggroTarget.GetComponent<ParasiteController>();
        // Respect the grace period granted when the host body was just killed
        if (parasite != null && !parasite.InGracePeriod)
            parasite.TakeDamage(_body.attackDamage);
    }

    private void MoveTo(Vector3 target, float speed)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
        {
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            return;
        }
        dir = dir.normalized;
        _rb.linearVelocity = new Vector3(dir.x * speed, _rb.linearVelocity.y, dir.z * speed);
        FaceTarget(target);
    }

    private void FaceTarget(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.forward = Vector3.Lerp(transform.forward, dir.normalized, 9f * Time.deltaTime);
    }

    private void PickWaypoint()
    {
        Vector2 r = Random.insideUnitCircle * patrolRadius;
        _waypoint = _patrolOrigin + new Vector3(r.x, 0f, r.y);
    }

    private void UpdateFootsteps()
    {
        float speed = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z).magnitude;
        if (speed < 0.5f) return;

        float interval = _state == AIState.Alert || _state == AIState.Attack
            ? _stepInterval * 0.55f : _stepInterval;
        _stepTimer -= Time.deltaTime;
        if (_stepTimer <= 0f)
        {
            _stepTimer = interval;
            ProceduralSFX.Play(ProceduralSFX.SoundType.Footstep, 0.12f);
        }
    }
}
