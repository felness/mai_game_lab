using UnityEngine;

// Renders world-space indicators on every NPC:
//   · ground ring    — teal (possessable) / gold (possessed) / red (alerted)
//   · crown marker   — visible only when this body is currently possessed
//   · class badge    — tiny colored cube floating above head
[DefaultExecutionOrder(100)]
public class BodyIndicator : MonoBehaviour
{
    private NPCBody   _body;
    private Renderer  _ringRenderer;
    private Transform _ring;
    private Transform _crown;
    private Renderer  _crownRenderer;
    private Transform _badge;
    private Renderer  _badgeRenderer;
    private NPC_AI    _ai;
    private float     _timer;
    private Light     _ringLight;

    private static readonly Color ColPossessable = new Color(0.25f, 0.9f, 0.65f);
    private static readonly Color ColPossessed   = new Color(1f,    0.85f, 0.15f);
    private static readonly Color ColAlert       = new Color(1f,    0.15f, 0.05f);
    private static readonly Color ColSuspicious  = new Color(1f,    0.55f, 0.05f);
    private static readonly Color ColGuard       = new Color(1f,    0.32f, 0.1f);
    private static readonly Color ColScientist   = new Color(0.2f,  0.5f,  1f);

    private void Start()
    {
        _body = GetComponent<NPCBody>();
        _ai   = GetComponent<NPC_AI>();
        BuildRing();
        BuildCrown();
        BuildBadge();
    }

    private void BuildRing()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "IndicatorRing";
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        go.transform.localScale    = new Vector3(0.9f, 0.025f, 0.9f);
        Object.Destroy(go.GetComponent<Collider>());
        _ring = go.transform;

        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        SetTransparentMat(mat, ColPossessable, ColPossessable * 2.5f);
        _ringRenderer = go.GetComponent<Renderer>();
        _ringRenderer.material = mat;

        var lg = new GameObject("RingLight");
        lg.transform.SetParent(_ring, false);
        _ringLight = lg.AddComponent<Light>();
        _ringLight.type      = LightType.Point;
        _ringLight.intensity = 0f;
        _ringLight.range     = 2.5f;
    }

    private void BuildCrown()
    {
        var pivot = new GameObject("Crown");
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = Vector3.up * 2.1f;
        _crown = pivot.transform;

        // diamond shape: 4 small cubes
        Color goldColor = new Color(1f, 0.85f, 0.1f);
        float[] angles = { 0f, 90f, 180f, 270f };
        foreach (float a in angles)
        {
            float rad = a * Mathf.Deg2Rad;
            var pt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pt.transform.SetParent(pivot.transform, false);
            pt.transform.localPosition = new Vector3(Mathf.Cos(rad) * 0.18f, 0f, Mathf.Sin(rad) * 0.18f);
            pt.transform.localScale    = Vector3.one * 0.1f;
            Object.Destroy(pt.GetComponent<Collider>());
            ApplyEmissiveMat(pt.GetComponent<Renderer>(), goldColor, goldColor * 4f);
        }

        // center diamond
        var center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        center.transform.SetParent(pivot.transform, false);
        center.transform.localScale = Vector3.one * 0.13f;
        Object.Destroy(center.GetComponent<Collider>());
        _crownRenderer = center.GetComponent<Renderer>();
        ApplyEmissiveMat(_crownRenderer, goldColor, goldColor * 6f);

        // light
        var lg = new GameObject("CrownLight");
        lg.transform.SetParent(pivot.transform, false);
        var cl = lg.AddComponent<Light>();
        cl.type      = LightType.Point;
        cl.color     = goldColor;
        cl.intensity = 2f;
        cl.range     = 3f;

        _crown.gameObject.SetActive(false);
    }

    private void BuildBadge()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ClassBadge";
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0.55f, 1.8f, 0f);
        go.transform.localScale    = new Vector3(0.18f, 0.18f, 0.08f);
        Object.Destroy(go.GetComponent<Collider>());
        _badge = go.transform;
        _badgeRenderer = go.GetComponent<Renderer>();

        Color badgeColor = _body?.bodyClass == NPCBody.BodyClass.Guard ? ColGuard : ColScientist;
        ApplyEmissiveMat(_badgeRenderer, badgeColor * 0.7f, badgeColor * 2f);
    }

    private void Update()
    {
        if (_body == null) return;
        _timer += Time.deltaTime;

        bool possessed   = _body.IsPossessed;
        bool alerted     = _ai != null && (_ai.CurrentState == NPC_AI.AIState.Alert || _ai.CurrentState == NPC_AI.AIState.Attack);
        bool suspicious  = _ai != null && _ai.CurrentState == NPC_AI.AIState.Suspicious;

        // Crown visibility
        if (_crown) _crown.gameObject.SetActive(possessed);
        if (possessed && _crown)
        {
            _crown.localRotation = Quaternion.Euler(0f, _timer * 80f, 0f);
            _crown.localPosition = new Vector3(0f, 2.1f + Mathf.Sin(_timer * 3f) * 0.06f, 0f);
        }

        // Ring color and pulse
        Color targetColor;
        if (possessed)       targetColor = ColPossessed;
        else if (alerted)    targetColor = ColAlert;
        else if (suspicious) targetColor = ColSuspicious;
        else                 targetColor = ColPossessable;

        float pulse = (Mathf.Sin(_timer * (possessed ? 4f : 2.2f)) + 1f) * 0.5f;
        float alpha = possessed ? 0.55f + pulse * 0.3f : 0.25f + pulse * 0.2f;
        if (alerted)  alpha = 0.15f + pulse * 0.15f;

        SetRingColor(new Color(targetColor.r, targetColor.g, targetColor.b, alpha), targetColor * (2f + pulse));
        if (_ringLight)
        {
            _ringLight.color     = targetColor;
            _ringLight.intensity = alpha * 1.2f;
        }

        // Ring subtle spin
        if (_ring) _ring.localRotation = Quaternion.Euler(0f, _timer * (possessed ? 35f : 12f), 0f);

        // Badge faces camera
        if (_badge && Camera.main != null)
            _badge.LookAt(Camera.main.transform);
    }

    private void SetRingColor(Color c, Color emit)
    {
        if (_ringRenderer == null) return;
        if (_ringRenderer.material.HasProperty("_BaseColor"))    _ringRenderer.material.SetColor("_BaseColor",    c);
        if (_ringRenderer.material.HasProperty("_EmissionColor")) _ringRenderer.material.SetColor("_EmissionColor", emit);
    }

    private void SetTransparentMat(Material mat, Color c, Color emit)
    {
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Surface"))   mat.SetFloat("_Surface", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emit);
        mat.renderQueue = 3000;
    }

    private void ApplyEmissiveMat(Renderer r, Color c, Color emit)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emit);
        r.material = mat;
    }
}
