using UnityEngine;
using UnityEngine.InputSystem;

// Scientist-exclusive ability: RMB throws a distraction orb toward the mouse cursor.
// Guards within radius investigate the orb's landing position.
[RequireComponent(typeof(NPCBody))]
public class DistractionAbility : MonoBehaviour
{
    [SerializeField] private float cooldown      = 5f;
    [SerializeField] private float throwRange    = 12f;
    [SerializeField] private float attractRadius = 8f;
    [SerializeField] private float orbLifetime   = 4f;
    [SerializeField] private float hackRange     = HackableTerminal.InteractionRange;

    private NPCBody _body;
    private float   _nextUseTime;

    public float CooldownRemaining => Mathf.Max(0f, _nextUseTime - Time.time);

    private void Awake() => _body = GetComponent<NPCBody>();

    private void Update()
    {
        if (!_body.IsPossessed) return;
        if (_body.bodyClass != NPCBody.BodyClass.Scientist) return;

        // RMB — throw distraction orb in facing direction
        if (Mouse.current?.rightButton.wasPressedThisFrame == true && Time.time >= _nextUseTime)
        {
            ThrowOrb(transform.position + transform.forward * throwRange);
            _nextUseTime = Time.time + cooldown;
        }

        // F — hack nearby terminal
        if (Keyboard.current?.fKey.wasPressedThisFrame == true)
            TryHackTerminal();
    }

    private void TryHackTerminal()
    {
        HackableTerminal nearest = null;
        float bestDist = hackRange;
        foreach (var t in Object.FindObjectsByType<HackableTerminal>(FindObjectsSortMode.None))
        {
            if (t == null || t.IsHacked) continue;
            float d = t.DistanceTo(transform.position);
            if (d < bestDist) { bestDist = d; nearest = t; }
        }

        if (nearest != null)
            nearest.TryHack();
        else
            GameUI.Instance?.ShowZoneWarning("Нет доступных терминалов рядом (радиус 2.8)");
    }

    private void ThrowOrb(Vector3 landPosition)
    {
        ProceduralSFX.Play(ProceduralSFX.SoundType.Distraction, 0.5f);

        var orb = new GameObject("DistractionOrb");
        orb.transform.position = transform.position + Vector3.up * 1f;
        var script = orb.AddComponent<OrbProjectile>();
        script.Init(landPosition, attractRadius, orbLifetime);
    }
}

// ── Arc-trajectory orb ───────────────────────────────────────────────
public class OrbProjectile : MonoBehaviour
{
    private Vector3 _start;
    private Vector3 _end;
    private float   _attractRadius;
    private float   _lifetime;
    private float   _t;
    private bool    _landed;
    private float   _landTime;
    private Renderer _renderer;
    private Light   _light;

    public void Init(Vector3 target, float radius, float lifetime)
    {
        _start        = transform.position;
        _end          = target;
        _attractRadius = radius;
        _lifetime     = lifetime;
        BuildVisual();
    }

    private void BuildVisual()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * 0.22f;
        Object.Destroy(go.GetComponent<Collider>());
        _renderer = go.GetComponent<Renderer>();

        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        Color c = new Color(1f, 0.8f, 0.1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 5f);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3000;
        _renderer.material = mat;

        var lg = new GameObject("OrbLight");
        lg.transform.SetParent(transform, false);
        _light = lg.AddComponent<Light>();
        _light.type      = LightType.Point;
        _light.color     = new Color(1f, 0.8f, 0.1f);
        _light.intensity = 2.5f;
        _light.range     = 4f;
    }

    private void Update()
    {
        if (!_landed)
        {
            _t += Time.deltaTime * 2.8f;
            float ft = Mathf.Clamp01(_t);

            Vector3 flat = Vector3.Lerp(_start, _end, ft);
            float arc = Mathf.Sin(ft * Mathf.PI) * 2.5f;
            transform.position = flat + Vector3.up * arc;

            if (ft >= 1f) Land();
        }
        else
        {
            float age   = Time.time - _landTime;
            float pulse = (Mathf.Sin(age * 14f) + 1f) * 0.5f;
            float alpha = Mathf.Clamp01((_lifetime - age) / 1.5f);

            if (_renderer?.material.HasProperty("_BaseColor") == true)
            {
                Color c = new Color(1f, 0.8f, 0.1f, alpha);
                _renderer.material.SetColor("_BaseColor", c);
                _renderer.material.SetColor("_EmissionColor", c * (3f + pulse * 4f));
            }
            if (_light) _light.intensity = (1.5f + pulse * 2f) * alpha;

            if (age >= _lifetime) Destroy(gameObject);
        }
    }

    private void Land()
    {
        _landed   = true;
        _landTime = Time.time;
        transform.position = _end;
        ProceduralSFX.Play(ProceduralSFX.SoundType.Distraction, 0.4f);

        // Send nearby guards to investigate this position
        var ais = Object.FindObjectsByType<NPC_AI>(FindObjectsSortMode.None);
        foreach (var ai in ais)
        {
            if (Vector3.Distance(transform.position, ai.transform.position) <= _attractRadius)
                ai.InvestigatePosition(_end);
        }
    }
}

// ── Mouse raycast utility (shared) ──────────────────────────────────
public static class MouseGroundUtility
{
    public static bool TryGetMouseGroundPoint(out Vector3 point, float planeHeight = 0f)
    {
        point = Vector3.zero;
        var cam = Camera.main;
        if (cam == null) return false;

        Vector3 mousePos = UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Vector3.zero;
        Ray ray = cam.ScreenPointToRay(new Vector3(mousePos.x, mousePos.y, 0f));
        var plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
        if (plane.Raycast(ray, out float dist))
        {
            point = ray.GetPoint(dist);
            return true;
        }
        return false;
    }
}
