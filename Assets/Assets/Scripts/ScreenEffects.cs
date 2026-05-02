using UnityEngine;

// Renders fullscreen effects via OnGUI — no post-processing stack required.
public class ScreenEffects : MonoBehaviour
{
    private static ScreenEffects s_instance;
    public static ScreenEffects Instance => s_instance;

    // Flash
    private Color  _flashColor;
    private float  _flashAlpha;
    private float  _flashDecay = 4f;

    // Persistent vignette driven by game state
    private float  _vignetteIntensity;

    // Scan line pulse when possessed body is damaged
    private float  _scanTimer;
    // Camera scan warning — yellow border that grows as confirmation timer fills
    private float  _camScanIntensity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Object.FindFirstObjectByType<ScreenEffects>() == null)
            new GameObject("[ScreenEffects]").AddComponent<ScreenEffects>();
    }

    private void Awake()
    {
        if (s_instance != null && s_instance != this) { Destroy(gameObject); return; }
        s_instance = this;
    }

    public static void Flash(Color color, float alpha = 0.6f, float decay = 5f)
    {
        if (s_instance == null) return;
        s_instance._flashColor = color;
        s_instance._flashAlpha = alpha;
        s_instance._flashDecay = decay;
    }

    private void Update()
    {
        _flashAlpha = Mathf.Max(0f, _flashAlpha - _flashDecay * Time.deltaTime);
        _scanTimer += Time.deltaTime;

        // drive vignette from game state
        float targetVignette = 0f;
        var parasite = ParasiteController.Instance;
        if (parasite != null)
        {
            if (parasite.IsVulnerable)
                targetVignette = Mathf.Lerp(0.25f, 0.65f, 1f - parasite.HealthFraction);
            else if (parasite.HasPossessedBody)
            {
                var deg = parasite.PossessedBody.GetComponent<BodyDegradation>();
                if (deg != null)
                {
                    if (deg.Progress > 0.55f)
                        targetVignette = Mathf.Lerp(0f, 0.55f, (deg.Progress - 0.55f) / 0.45f);
                }
            }
        }

        float alertBonus = (AggressionSystem.Instance?.GlobalAlert ?? 0f) > 0.8f ? 0.15f : 0f;
        _vignetteIntensity = Mathf.Lerp(_vignetteIntensity, targetVignette + alertBonus, 3f * Time.deltaTime);

        // Camera scan: find highest scan progress across all active cameras
        float maxScan = 0f;
        foreach (var cam in Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
            if (cam.IsSuspecting) maxScan = Mathf.Max(maxScan, cam.SuspectProgress);
        _camScanIntensity = Mathf.Lerp(_camScanIntensity, maxScan, 6f * Time.deltaTime);
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;

        DrawVignette();
        DrawFlash();
        DrawScanLines();
        DrawCameraScan();
    }

    private void DrawVignette()
    {
        if (_vignetteIntensity < 0.01f) return;

        // Determine vignette color based on state
        Color vigCol = Color.red;
        var parasite = ParasiteController.Instance;
        if (parasite != null && parasite.IsVulnerable)
            vigCol = new Color(0.9f, 0.1f, 0.05f);
        else if (parasite != null && parasite.HasPossessedBody)
        {
            var phase = parasite.PossessedBody.Phase;
            vigCol = phase == NPCBody.DegradationPhase.Damaged
                ? new Color(1f, 0.35f, 0f)
                : new Color(0.6f, 0f, 0f);
        }

        int steps = 12;
        float w = Screen.width;
        float h = Screen.height;
        for (int i = 0; i < steps; i++)
        {
            float t   = (float)i / steps;
            float s   = t * _vignetteIntensity;
            float px  = w * t * 0.5f;
            float py  = h * t * 0.5f;
            GUI.color = new Color(vigCol.r, vigCol.g, vigCol.b, s * 0.18f);
            GUI.DrawTexture(new Rect(0, 0, w, h - py * 2f > 0 ? h : 0), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(0, 0, px, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(w - px, 0, px, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(0, 0, w, py), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(0, h - py, w, py), Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
        }
        GUI.color = Color.white;
    }

    private void DrawFlash()
    {
        if (_flashAlpha < 0.01f) return;
        GUI.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void DrawCameraScan()
    {
        if (_camScanIntensity < 0.02f) return;
        float w = Screen.width;
        float h = Screen.height;
        float pulse = (Mathf.Sin(Time.time * 14f) + 1f) * 0.5f;
        float alpha = _camScanIntensity * (0.10f + pulse * 0.14f);
        float border = _camScanIntensity * h * 0.06f;

        GUI.color = new Color(1f, 0.88f, 0.05f, alpha);
        GUI.DrawTexture(new Rect(0,         0,          w,      border), Texture2D.whiteTexture);  // top
        GUI.DrawTexture(new Rect(0,         h - border, w,      border), Texture2D.whiteTexture);  // bottom
        GUI.DrawTexture(new Rect(0,         0,          border, h),      Texture2D.whiteTexture);  // left
        GUI.DrawTexture(new Rect(w - border,0,          border, h),      Texture2D.whiteTexture);  // right
        GUI.color = Color.white;
    }

    private void DrawScanLines()
    {
        var parasite = ParasiteController.Instance;
        if (parasite == null || !parasite.HasPossessedBody) return;
        var deg = parasite.PossessedBody.GetComponent<BodyDegradation>();
        if (deg == null || deg.Progress < 0.62f) return;

        float intensity = (deg.Progress - 0.62f) / 0.38f;
        float pulse = (Mathf.Sin(_scanTimer * 12f) + 1f) * 0.5f;
        GUI.color = new Color(1f, 0.3f, 0.1f, intensity * pulse * 0.06f);
        int lines = 8;
        float lh = Screen.height / (float)lines;
        float offset = (_scanTimer * 40f) % lh;
        for (int i = 0; i < lines + 1; i++)
            GUI.DrawTexture(new Rect(0, i * lh - offset, Screen.width, lh * 0.3f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
