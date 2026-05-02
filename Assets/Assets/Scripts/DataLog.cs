using UnityEngine;

public class DataLog : MonoBehaviour
{
    [SerializeField] public int logIndex = 0;

    private float _timer;
    private Renderer _renderer;
    private Light    _light;

    private void Awake()
    {
        BuildVisual();
        var col = gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius    = 0.7f;
    }

    private void BuildVisual()
    {
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "LogOrb";
        orb.transform.SetParent(transform, false);
        orb.transform.localScale    = Vector3.one * 0.32f;
        orb.transform.localPosition = Vector3.up * 0.4f;
        Object.Destroy(orb.GetComponent<Collider>());
        _renderer = orb.GetComponent<Renderer>();

        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        Color c = new Color(0.9f, 0.85f, 0.2f);
        if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor",    c);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 3.5f);
        if (mat.HasProperty("_Surface"))      mat.SetFloat("_Surface", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3000;
        _renderer.material = mat;

        var lightGO = new GameObject("LogLight");
        lightGO.transform.SetParent(orb.transform, false);
        _light = lightGO.AddComponent<Light>();
        _light.type      = LightType.Point;
        _light.color     = new Color(1f, 0.9f, 0.3f);
        _light.intensity = 1.8f;
        _light.range     = 3.5f;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        float pulse = (Mathf.Sin(_timer * 2.2f) + 1f) * 0.5f;

        var orb = _renderer.transform;
        orb.localPosition = new Vector3(0f, 0.4f + Mathf.Sin(_timer * 1.6f) * 0.06f, 0f);
        orb.localRotation = Quaternion.Euler(0f, _timer * 45f, 0f);

        if (_renderer.material.HasProperty("_EmissionColor"))
        {
            Color c = new Color(0.9f, 0.85f, 0.2f) * (2f + pulse * 2.5f);
            _renderer.material.SetColor("_EmissionColor", c);
        }
        if (_light) _light.intensity = 1.2f + pulse * 1.2f;
    }

    private void OnTriggerEnter(Collider other)
    {
        bool isPlayer = other.GetComponent<ParasiteController>() != null
                     || other.GetComponent<NPCBody>()?.IsPossessed == true;
        if (!isPlayer) return;

        if (logIndex >= 0 && logIndex < NarrativeSystem.DataLogs.Length)
            GameUI.Instance?.ShowDataLog(NarrativeSystem.DataLogs[logIndex]);

        Destroy(gameObject);
    }
}
