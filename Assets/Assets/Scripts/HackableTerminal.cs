using UnityEngine;

public class HackableTerminal : MonoBehaviour
{
    public const float InteractionRange = 4.2f;

    public bool IsHacked { get; private set; }

    private Renderer _screen;
    private Light    _light;
    private Transform _marker;
    private Renderer  _markerRenderer;
    private Material  _markerMat;
    private float     _timer;

    private void Start()
    {
        _screen = GetComponent<Renderer>();
        _light  = GetComponentInChildren<Light>();
        BuildMarker();
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_marker == null || _markerMat == null) return;

        bool active = !IsHacked;
        _marker.gameObject.SetActive(active);
        if (!active) return;

        _marker.localRotation = Quaternion.Euler(0f, _timer * 45f, 0f);
        float pulse = (Mathf.Sin(_timer * 4f) + 1f) * 0.5f;
        Color c = new Color(0.1f, 0.95f, 0.75f, 0.28f + pulse * 0.24f);
        if (_markerMat.HasProperty("_BaseColor")) _markerMat.SetColor("_BaseColor", c);
        if (_markerMat.HasProperty("_EmissionColor")) _markerMat.SetColor("_EmissionColor", new Color(0.1f, 0.95f, 0.75f) * (2f + pulse * 2f));
    }

    public bool TryHack()
    {
        if (IsHacked) return false;
        IsHacked = true;

        // Shift color from teal → amber to signal hacked state
        if (_screen?.material.HasProperty("_BaseColor") == true)
        {
            _screen.material.SetColor("_BaseColor",    new Color(0.9f, 0.5f, 0.05f) * 0.4f);
            _screen.material.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.1f) * 3f);
        }
        if (_light) { _light.color = new Color(1f, 0.5f, 0.1f); _light.intensity = 1.4f; }

        // Blind all cameras within 13 units of this terminal
        int camCount = 0;
        foreach (var cam in Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
        {
            if (Vector3.Distance(transform.position, cam.transform.position) < 13f)
            {
                cam.DisableTemporarily(8f);
                camCount++;
            }
        }

        AggressionSystem.Instance?.OnTerminalHacked(transform.position);
        string camMsg = camCount > 0 ? $"Камер отключено: {camCount}. " : "";
        GameUI.Instance?.ShowNarrativeBanner("ВЗЛОМ ТЕРМИНАЛА", camMsg + "Уровень тревоги снижен.");
        ProceduralSFX.Play(ProceduralSFX.SoundType.Distraction, 0.7f);
        return true;
    }

    public float DistanceTo(Vector3 position)
    {
        Vector3 a = transform.position;
        a.y = 0f;
        Vector3 b = position;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public bool IsInRange(Vector3 position) => DistanceTo(position) <= InteractionRange;

    private void BuildMarker()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "TerminalHackMarker";
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.75f, 0f);
        go.transform.localScale = new Vector3(1.3f, 0.025f, 1.3f);
        Object.Destroy(go.GetComponent<Collider>());
        _marker = go.transform;
        _markerRenderer = go.GetComponent<Renderer>();

        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        _markerMat = new Material(lit);
        _markerMat.name = "M_TerminalHackMarker_Runtime";
        if (_markerMat.HasProperty("_Surface")) _markerMat.SetFloat("_Surface", 1f);
        _markerMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        _markerMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        _markerMat.SetInt("_ZWrite", 0);
        _markerMat.EnableKeyword("_ALPHABLEND_ON");
        _markerMat.EnableKeyword("_EMISSION");
        _markerMat.renderQueue = 3003;
        _markerRenderer.material = _markerMat;

        if (_light == null)
        {
            var lg = new GameObject("TerminalHackLight");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = Vector3.up * 0.1f;
            _light = lg.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(0.1f, 0.9f, 0.7f);
            _light.intensity = 1.2f;
            _light.range = 3.5f;
        }
    }
}
