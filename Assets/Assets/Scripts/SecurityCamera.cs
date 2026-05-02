using UnityEngine;

public class SecurityCamera : MonoBehaviour
{
    [Header("Sweep")]
    [SerializeField] private float sweepAngle  = 90f;
    [SerializeField] private float sweepSpeed  = 28f;
    [SerializeField] private float pauseAtEnd  = 0.9f;

    [Header("Detection")]
    [SerializeField] private float detectionRange  = 9f;
    [SerializeField] private float detectionAngle  = 35f;
    [SerializeField] private float confirmTime     = 0.8f;
    [SerializeField] private float alarmCooldown   = 10f;

    private float   _sweep;
    private float   _sweepDir = 1f;
    private float   _pauseTimer;
    private float   _suspectTimer;
    private float   _nextAlarmTime;
    private float   _nextPatrolNotifyTime;
    private bool    _alarmed;
    private float   _alarmTimer;
    private bool    _forcedOff;
    private float   _reenableTime;

    private Transform _head;
    private Renderer  _ledRenderer;
    private Renderer  _coneMR;
    private Material  _coneMat;
    private Light     _spotLight;

    private static readonly Color ColIdle    = new Color(0.1f, 0.8f, 0.2f);
    private static readonly Color ColSuspect = new Color(1f,   0.7f, 0f);
    private static readonly Color ColAlarm   = new Color(1f,   0.1f, 0.05f);

    // Public state for ScreenEffects / GameUI
    public bool  IsDisabled     => _forcedOff;
    public bool  IsSuspecting   => _suspectTimer > 0f && !_forcedOff;
    public float SuspectProgress => Mathf.Clamp01(_suspectTimer / confirmTime);

    private void Awake() => BuildVisual();

    private void BuildVisual()
    {
        // Mount bracket
        var bracket = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bracket.name = "CamBracket";
        bracket.transform.SetParent(transform, false);
        bracket.transform.localScale  = new Vector3(0.18f, 0.18f, 0.35f);
        bracket.transform.localPosition = new Vector3(0f, 0f, 0.18f);
        Object.Destroy(bracket.GetComponent<Collider>());
        ApplyMat(bracket, new Color(0.15f, 0.15f, 0.18f), Color.black);

        // Rotating head
        _head = new GameObject("CamHead").transform;
        _head.SetParent(transform, false);
        _head.localPosition = new Vector3(0f, 0f, 0.36f);

        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "CamBody";
        body.transform.SetParent(_head, false);
        body.transform.localScale    = new Vector3(0.22f, 0.14f, 0.22f);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Object.Destroy(body.GetComponent<Collider>());
        ApplyMat(body, new Color(0.12f, 0.12f, 0.15f), Color.black);

        var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lens.name = "CamLens";
        lens.transform.SetParent(_head, false);
        lens.transform.localScale    = new Vector3(0.14f, 0.14f, 0.14f);
        lens.transform.localPosition = new Vector3(0f, 0f, 0.15f);
        Object.Destroy(lens.GetComponent<Collider>());
        _ledRenderer = lens.GetComponent<Renderer>();
        ApplyEmissiveMat(_ledRenderer, ColIdle, ColIdle * 3f);

        // Spotlight for cone visualization
        var lightGO = new GameObject("CamSpot");
        lightGO.transform.SetParent(_head, false);
        lightGO.transform.localPosition = new Vector3(0f, 0f, 0.2f);
        _spotLight = lightGO.AddComponent<Light>();
        _spotLight.type      = LightType.Spot;
        _spotLight.spotAngle = detectionAngle * 2f;
        _spotLight.range     = detectionRange;
        _spotLight.intensity = 0.6f;
        _spotLight.color     = ColIdle;

        BuildFloorCone();
    }

    // ── Floor cone — flat sector mesh projected onto ground ──────────

    private void BuildFloorCone()
    {
        var go = new GameObject("FloorCone");
        go.transform.SetParent(_head, false);

        // Camera is at ~Y=2.8 world; floor is at ~Y=0.3.
        // In _head local space the floor is this far below.
        float floorY = -(transform.position.y - 0.32f);

        int   segs    = 22;
        float halfRad = detectionAngle * Mathf.Deg2Rad;

        var verts = new Vector3[segs + 2];
        var tris  = new int[segs * 3];

        verts[0] = new Vector3(0f, floorY, 0f);
        for (int i = 0; i <= segs; i++)
        {
            float a = Mathf.Lerp(-halfRad, halfRad, i / (float)segs);
            verts[i + 1] = new Vector3(
                Mathf.Sin(a) * detectionRange,
                floorY,
                Mathf.Cos(a) * detectionRange);
        }
        for (int i = 0; i < segs; i++)
        {
            tris[i * 3] = 0; tris[i * 3 + 1] = i + 2; tris[i * 3 + 2] = i + 1;
        }

        var mesh = new Mesh { name = "ConeMesh" };
        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();

        go.AddComponent<MeshFilter>().mesh = mesh;
        _coneMR = go.AddComponent<MeshRenderer>();
        _coneMR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _coneMR.receiveShadows    = false;

        var lit = Shader.Find("Universal Render Pipeline/Unlit")
                  ?? Shader.Find("Universal Render Pipeline/Lit")
                  ?? Shader.Find("Standard");
        _coneMat = new Material(lit);
        _coneMat.name = "M_CameraVision_Runtime";
        if (_coneMat.HasProperty("_Surface")) _coneMat.SetFloat("_Surface", 1f);
        if (_coneMat.HasProperty("_Cull")) _coneMat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        _coneMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        _coneMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        _coneMat.SetInt("_ZWrite", 0);
        _coneMat.EnableKeyword("_ALPHABLEND_ON");
        _coneMat.EnableKeyword("_EMISSION");
        _coneMat.renderQueue = 3002;
        _coneMR.material = _coneMat;
        SetConeColor(ColIdle, 0.18f);
    }

    private void Update()
    {
        if (_forcedOff)
        {
            SetConeColor(Color.black, 0f);
            if (Time.time >= _reenableTime)
            {
                _forcedOff = false;
                if (_spotLight) { _spotLight.enabled = true; _spotLight.color = ColIdle; }
                SetLedColor(ColIdle, ColIdle * 3f);
                SetConeColor(ColIdle, 0.18f);
            }
            return;
        }
        UpdateSweep();
        UpdateDetection();
        UpdateAlarmVisual();
    }

    public void DisableTemporarily(float duration = 9f)
    {
        _forcedOff    = true;
        _reenableTime = Time.time + duration;
        _suspectTimer = 0f;
        if (_spotLight) _spotLight.enabled = false;
        SetLedColor(Color.black, Color.black);
        SetConeColor(Color.black, 0f);
        GameUI.Instance?.ShowNarrativeBanner("КАМЕРА ОТКЛЮЧЕНА", "Система слежения деактивирована на 9 секунд.");
        ProceduralSFX.Play(ProceduralSFX.SoundType.Distraction, 0.5f);
    }

    private void UpdateSweep()
    {
        if (_pauseTimer > 0f)
        {
            _pauseTimer -= Time.deltaTime;
            return;
        }

        _sweep += _sweepDir * sweepSpeed * Time.deltaTime;
        if (Mathf.Abs(_sweep) >= sweepAngle * 0.5f)
        {
            _sweepDir  = -_sweepDir;
            _sweep     = Mathf.Clamp(_sweep, -sweepAngle * 0.5f, sweepAngle * 0.5f);
            _pauseTimer = pauseAtEnd;
        }

        if (_head) _head.localRotation = Quaternion.Euler(0f, _sweep, 0f);
    }

    private void UpdateDetection()
    {
        if (Time.time < _nextAlarmTime) return;
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;

        Transform suspect = GetSuspectTarget();

        if (suspect != null)
        {
            _suspectTimer += Time.deltaTime;
            float p = SuspectProgress;
            Color scanCol = Color.Lerp(ColIdle, ColSuspect, p);
            SetLedColor(scanCol, scanCol * (3f + p * 3f));
            if (_spotLight) _spotLight.color = scanCol;
            SetConeColor(scanCol, 0.18f + p * 0.30f);

            if (Time.time >= _nextPatrolNotifyTime)
            {
                _nextPatrolNotifyTime = Time.time + 1f;
                AggressionSystem.Instance?.NotifyCameraSight(suspect.position, 16f);
            }

            if (_suspectTimer >= confirmTime)
            {
                TriggerAlarm(suspect);
                _suspectTimer = 0f;
            }
        }
        else
        {
            _suspectTimer = Mathf.Max(0f, _suspectTimer - Time.deltaTime * 2f);
            if (!_alarmed)
            {
                SetLedColor(ColIdle, ColIdle * 3f);
                if (_spotLight) _spotLight.color = ColIdle;
                SetConeColor(ColIdle, 0.18f);
            }
        }
    }

    private Transform GetSuspectTarget()
    {
        if (_head == null) return null;
        Vector3 camForward = _head.forward;
        Vector3 camPos     = _head.position;

        // Bare parasite is only detectable during the vulnerability window — same rule as guards
        var parasite = ParasiteController.Instance;
        if (parasite != null && !parasite.IsPossessing && parasite.IsVulnerable)
        {
            if (InCone(camPos, camForward, parasite.transform.position))
                return parasite.transform;
        }

        if (parasite != null && parasite.HasPossessedBody)
        {
            var body = parasite.PossessedBody;
            if (InCone(camPos, camForward, body.transform.position))
                return body.transform;
        }

        return null;
    }

    private bool InCone(Vector3 origin, Vector3 forward, Vector3 target)
    {
        Vector3 toTarget = target - origin;
        toTarget.y = 0f;
        Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
        if (toTarget.magnitude > detectionRange || flatForward.sqrMagnitude < 0.01f) return false;
        float angle = Vector3.Angle(flatForward.normalized, toTarget.normalized);
        return angle <= detectionAngle;
    }

    private void TriggerAlarm(Transform suspectTransform)
    {
        _alarmed       = true;
        _alarmTimer    = 2.5f;
        _nextAlarmTime = Time.time + alarmCooldown;
        AggressionSystem.Instance?.NotifyCameraSight(suspectTransform.position, 22f, 0.12f);

        var parasite = ParasiteController.Instance;
        bool isBareParsaite = parasite != null && !parasite.IsPossessing
                              && suspectTransform == parasite.transform;

        if (isBareParsaite)
        {
            // True form spotted → maximum threat, all guards in entire facility alert
            AggressionSystem.Instance?.NotifyAggression(suspectTransform.position, 999f, 0.6f);
            GameUI.Instance?.ShowNarrativeBanner(
                "ФОРМА Ζ-7 ЗАФИКСИРОВАНА",
                "Директор: все силы на перехват. Немедленно.");
        }
        else
        {
            // Suspicious body → zone-level response
            AggressionSystem.Instance?.NotifyZoneViolation(suspectTransform.position);
            GameUI.Instance?.ShowZoneWarning("КАМЕРА: подозрительная активность зафиксирована!");
        }

        ScreenEffects.Flash(ColAlarm, 0.35f, 4f);
    }

    private void UpdateAlarmVisual()
    {
        if (!_alarmed) return;
        _alarmTimer -= Time.deltaTime;
        float blink = Mathf.Round(Time.time * 8f) % 2 == 0 ? 1f : 0f;
        Color c = Color.Lerp(Color.black, ColAlarm, blink);
        SetLedColor(c, ColAlarm * 4f * blink);
        if (_spotLight) _spotLight.color = ColAlarm;
        SetConeColor(ColAlarm, 0.28f * blink);
        if (_alarmTimer <= 0f)
        {
            _alarmed = false;
            SetLedColor(ColIdle, ColIdle * 3f);
            SetConeColor(ColIdle, 0.18f);
        }
    }

    private void SetConeColor(Color c, float alpha)
    {
        if (_coneMat == null) return;
        if (_coneMat.HasProperty("_BaseColor"))
            _coneMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha));
        if (_coneMat.HasProperty("_Color"))
            _coneMat.SetColor("_Color", new Color(c.r, c.g, c.b, alpha));
        if (_coneMat.HasProperty("_EmissionColor"))
            _coneMat.SetColor("_EmissionColor", c * 1.8f);
    }

    private void SetLedColor(Color c, Color emit)
    {
        if (_ledRenderer == null) return;
        if (_ledRenderer.material.HasProperty("_BaseColor"))
            _ledRenderer.material.SetColor("_BaseColor", c);
        if (_ledRenderer.material.HasProperty("_EmissionColor"))
            _ledRenderer.material.SetColor("_EmissionColor", emit);
    }

    private void ApplyMat(GameObject go, Color c, Color emit)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor",    c);
        if (mat.HasProperty("_EmissionColor")){ mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emit); }
        go.GetComponent<Renderer>().material = mat;
    }

    private void ApplyEmissiveMat(Renderer r, Color c, Color emit)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor",    c);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emit);
        r.material = mat;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        if (_head) Gizmos.DrawRay(_head.position, _head.forward * detectionRange);
    }
}
