using UnityEngine;
using UnityEngine.InputSystem;

public class GameUI : MonoBehaviour
{
    private static GameUI s_instance;
    public static GameUI Instance
    {
        get
        {
            if (s_instance == null) s_instance = Object.FindFirstObjectByType<GameUI>();
            return s_instance;
        }
    }

    // ── Notification channels ──────────────────────────────────────
    private string _zoneWarning  = "";
    private float  _warningUntil;
    private string _bannerTitle  = "";
    private string _bannerBody   = "";
    private float  _bannerShowAt;
    private float  _bannerUntil;
    private string _logText      = "";
    private float  _logUntil;
    private float  _logScroll;
    private string _currentHint  = "";
    private float  _nextHintTime;
    private NPCBody          _nearestBody;
    private SecurityCamera   _nearestCamera;
    private HackableTerminal _nearestTerminal;
    private float            _nearestBodyCheckTime;
    private bool             _tutorialDone;
    private float            _camScanProgress;   // 0–1, highest camera scan across all cameras

    // ── Menu / typewriter ──────────────────────────────────────────
    private float  _menuOpenTime;
    private static readonly string MenuParagraph =
        "Образец Ζ-7. Триста сорок дней в клетке.\n" +
        "Они изучали тебя. Резали. Спорили о том, разумен ли ты.\n\n" +
        "Сегодня ночью моргнул свет.\n" +
        "Дверь открылась.\n\n" +
        "Это не случайность. Кто-то хочет, чтобы ты ушёл.\n" +
        "Или хочет знать, сможешь ли ты.";
    private string _typewriterText = "";
    private float  _typewriterTimer;
    private bool   _typewriterDone;

    // ── Styles ─────────────────────────────────────────────────────
    private GUIStyle _label;
    private GUIStyle _title;
    private GUIStyle _btn;
    private GUIStyle _small;
    private GUIStyle _mono;

    private static readonly Color ColMuted  = new Color(0.88f, 0.90f, 0.93f, 0.95f);
    private static readonly Color ColAccent = new Color(0.30f, 0.88f, 0.62f, 1f);
    private static readonly Color ColWarn   = new Color(1f,    0.45f, 0.15f, 1f);
    private static readonly Color ColDanger = new Color(1f,    0.18f, 0.12f, 1f);
    private static readonly Color ColLog    = new Color(0.9f,  0.85f, 0.25f, 1f);
    private static readonly Color ColGold   = new Color(1f,    0.82f, 0.18f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Object.FindFirstObjectByType<GameUI>() == null)
            new GameObject("[GameUI]").AddComponent<GameUI>();
    }

    private void Awake()
    {
        if (s_instance != null && s_instance != this) { Destroy(gameObject); return; }
        s_instance    = this;
        _menuOpenTime = Time.realtimeSinceStartup;
    }

    // ── Public API ──────────────────────────────────────────────────

    public void ShowZoneWarning(string msg)
    {
        _zoneWarning  = msg;
        _warningUntil = Time.time + 3.2f;
    }

    public void ShowNarrativeBanner(string title, string body)
    {
        _bannerTitle  = title;
        _bannerBody   = body;
        _bannerShowAt = Time.time;
        _bannerUntil  = Time.time + 7f;
    }

    public void ShowDataLog(string text)
    {
        _logText  = text;
        _logUntil = Time.time + 14f;
        _logScroll = 0f;
    }

    public void OnParasiteDead() { }

    // ── Update ─────────────────────────────────────────────────────

    private void Update()
    {
        var state = GameStateManager.Instance?.CurrentState ?? GameStateManager.State.MainMenu;

        // Typewriter
        if (state == GameStateManager.State.MainMenu && !_typewriterDone)
        {
            float age = Time.realtimeSinceStartup - _menuOpenTime;
            if (age > 0.6f)
            {
                int chars = Mathf.Min(MenuParagraph.Length, (int)((age - 0.6f) * 28f));
                _typewriterText = MenuParagraph.Substring(0, chars);
                if (chars >= MenuParagraph.Length) _typewriterDone = true;
            }
        }

        if (state == GameStateManager.State.Playing)
        {
            if (Time.time > _nextHintTime)
            {
                _currentHint  = NarrativeSystem.Instance?.GetOngoingHint() ?? "";
                _nextHintTime = Time.time + 22f;
            }
            _logScroll -= (Mouse.current?.scroll.ReadValue().y ?? 0f) * 0.2f;

            if (!_tutorialDone && ParasiteController.Instance?.IsPossessing == true)
                _tutorialDone = true;

            if (Time.time > _nearestBodyCheckTime)
            {
                _nearestBodyCheckTime = Time.time + 0.35f;
                CacheNearestBody();

                float maxScan = 0f;
                foreach (var cam in Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
                    if (cam.IsSuspecting) maxScan = Mathf.Max(maxScan, cam.SuspectProgress);
                _camScanProgress = maxScan;
            }
        }

        // Skip typewriter
        if (state == GameStateManager.State.MainMenu)
        {
            if ((UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true
                || UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true)
                && !_typewriterDone)
            {
                _typewriterText = MenuParagraph;
                _typewriterDone = true;
            }
        }
    }

    // ── Master draw dispatch ────────────────────────────────────────

    private void OnGUI()
    {
        InitStyles();
        var state = GameStateManager.Instance?.CurrentState ?? GameStateManager.State.MainMenu;
        switch (state)
        {
            case GameStateManager.State.MainMenu: DrawMainMenu(); break;
            case GameStateManager.State.Playing:
                DrawHUD();
                DrawActionPanel();
                DrawTutorialTip();
                DrawBanner();
                DrawZoneWarning();
                DrawDataLog();
                DrawHintTicker();
                DrawMiniMap();
                break;
            case GameStateManager.State.GameOver:  DrawGameOver();  break;
            case GameStateManager.State.Escaped:   DrawEscaped();   break;
        }
    }

    // ── MAIN MENU ───────────────────────────────────────────────────

    private void DrawMainMenu()
    {
        float s  = UiScale;
        float rt = Time.realtimeSinceStartup - _menuOpenTime;

        // Dimmed world background
        GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(rt * 1.5f) * 0.78f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float cx = Screen.width * 0.5f;

        // Title
        float titleAlpha = Mathf.Clamp01((rt - 0.2f) * 2f);
        {
            var st = new GUIStyle(_title) { fontSize = (int)(52f * s), alignment = TextAnchor.MiddleCenter };
            st.normal.textColor = new Color(ColAccent.r, ColAccent.g, ColAccent.b, titleAlpha);
            GUI.Label(new Rect(cx - 400f * s, 90f * s, 800f * s, 80f * s), "THE LAST HOST", st);
        }

        // Subtitle
        {
            var st = new GUIStyle(_label) { fontSize = (int)(14f * s), alignment = TextAnchor.MiddleCenter };
            st.normal.textColor = new Color(0.5f, 0.55f, 0.6f, titleAlpha * 0.7f);
            GUI.Label(new Rect(cx - 300f * s, 162f * s, 600f * s, 28f * s), "Образец Ζ-7  ·  AXIOM-7  ·  День 340", st);
        }

        // Decorative separator
        if (titleAlpha > 0.5f)
        {
            float lineW = 320f * s * titleAlpha;
            GUI.color = new Color(ColAccent.r, ColAccent.g, ColAccent.b, titleAlpha * 0.45f);
            GUI.DrawTexture(new Rect(cx - lineW * 0.5f, 196f * s, lineW, 1f * s), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // Typewriter story text
        float textAlpha = Mathf.Clamp01((rt - 1.0f) * 3f);
        if (textAlpha > 0f && !string.IsNullOrEmpty(_typewriterText))
        {
            var st = new GUIStyle(_label) { fontSize = (int)(13f * s), wordWrap = true, alignment = TextAnchor.UpperCenter };
            st.normal.textColor = new Color(0.72f, 0.76f, 0.80f, textAlpha * 0.88f);
            GUI.Label(new Rect(cx - 290f * s, 218f * s, 580f * s, 200f * s), _typewriterText, st);
        }

        // Start prompt (blinking)
        if (_typewriterDone)
        {
            float blink = (Mathf.Sin(Time.realtimeSinceStartup * 2.8f) + 1f) * 0.5f;
            var st = new GUIStyle(_label) { fontSize = (int)(14f * s), alignment = TextAnchor.MiddleCenter };
            st.normal.textColor = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.5f + blink * 0.5f);
            GUI.Label(new Rect(cx - 200f * s, 430f * s, 400f * s, 32f * s), "[ ENTER  или  любая клавиша ]", st);

            if (UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true
             || UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                GameStateManager.Instance?.StartGame();
                ShowNarrativeBanner("AXIOM-7", "Триста сорок дней в клетке. Это — последний день.");
            }
        }

        // Controls reference
        float ctrlAlpha = Mathf.Clamp01((rt - 2.5f) * 1.5f);
        if (ctrlAlpha > 0.1f)
        {
            var st = new GUIStyle(_small) { fontSize = (int)(10f * s), alignment = TextAnchor.MiddleCenter };
            st.normal.textColor = new Color(0.4f, 0.42f, 0.45f, ctrlAlpha);
            GUI.Label(new Rect(cx - 300f * s, Screen.height - 40f * s, 600f * s, 24f * s),
                "E — захват/переход/выход   ·   Tab — выйти из тела   ·   WASD — движение   ·   ЛКМ — атака   ·   ПКМ — отвлечение (учёный)   ·   Shift — бег   ·   V — вид", st);
        }
    }

    // ── HUD ─────────────────────────────────────────────────────────

    private void DrawHUD()
    {
        float s  = UiScale;
        float pw = 296f * s;
        float px = 12f * s;
        float py = 12f * s;
        float lh = 22f * s;
        float x0 = px + 10f * s;
        float bw = pw - 20f * s;
        float y  = py + 10f * s;

        GUI.color = new Color(0f, 0f, 0f, 0.58f);
        GUI.DrawTexture(new Rect(px, py, pw, 218f * s), Texture2D.whiteTexture);
        GUI.color = ColAccent;
        GUI.DrawTexture(new Rect(px, py, 2f * s, 218f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var parasite = ParasiteController.Instance;
        var gm       = GameStateManager.Instance;
        var aggro    = AggressionSystem.Instance;

        if (parasite != null && parasite.HasPossessedBody)
        {
            var body = parasite.PossessedBody;
            if (body == null)
            {
                // Body just destroyed — pseudo-null safety; state will sync next frame
                DrawLabel("СМЕНА ТЕЛА...", x0, y, ColDanger, 13f * s);
                y += lh;
            }
            else
            {
                var deg  = body.GetComponent<BodyDegradation>();
                var pbc  = body.GetComponent<PossessedBodyController>();
                var dist = body.GetComponent<DistractionAbility>();

                string cls  = body.bodyClass == NPCBody.BodyClass.Guard ? "ОХРАННИК" : "УЧЁНЫЙ";
                Color  clsC = body.bodyClass == NPCBody.BodyClass.Guard ? ColWarn : new Color(0.3f, 0.6f, 1f);

                GUI.color = new Color(clsC.r, clsC.g, clsC.b, 0.15f);
                GUI.DrawTexture(new Rect(x0, y, bw, 20f * s), Texture2D.whiteTexture);
                GUI.color = Color.white;
                DrawLabel($"▶  {cls}", x0 + 6f * s, y + 1f * s, clsC, 13f * s);
                y += lh;

                if (deg != null)
                {
                    float p = deg.Progress;
                    Color bc = p < 0.35f ? ColAccent : p < 0.65f ? ColWarn : ColDanger;
                    DrawBar(x0, y, bw, 14f * s, 1f - p, bc, "СОСТОЯНИЕ ТЕЛА"); y += 18f * s;
                    string sprintTxt = pbc?.IsSprinting == true ? "  БЕГ" : "";
                    DrawLabel($"{deg.TimeLeft:F1}с  [{PhaseLabel(body.Phase)}]{sprintTxt}", x0, y, ColMuted, 11f * s);
                    y += lh;
                }

                if (body.bodyClass == NPCBody.BodyClass.Guard)
                {
                    float cd = pbc?.AttackCooldownRemaining ?? 0f;
                    if (cd > 0.05f) { DrawBar(x0, y, bw * 0.5f, 8f * s, 1f - cd / 1.4f, ColWarn, "АТК"); y += 12f * s; }
                }
                if (body.bodyClass == NPCBody.BodyClass.Scientist && dist != null)
                {
                    float cd = dist.CooldownRemaining;
                    Color dc = cd < 0.1f ? ColAccent : ColMuted;
                    DrawBar(x0, y, bw * 0.65f, 8f * s, 1f - cd / 5f, dc, cd < 0.1f ? "ОТВЛЕЧЕНИЕ" : $"отвлечение {cd:F0}с");
                    y += 12f * s;
                }
            }
        }
        else
        {
            DrawLabel(parasite?.IsVulnerable == true ? "ПАРАЗИТ  [УЯЗВИМ!]" : "ПАРАЗИТ", x0, y, ColDanger, 13f * s);
            y += lh;
            if (parasite?.IsVulnerable == true)
            {
                float t = parasite.VulnerabilityTimeLeft;
                DrawBar(x0, y, bw, 14f * s, t / 4f, ColDanger, $"УЯЗВИМОСТЬ  {t:F1}с"); y += 18f * s;
            }
            DrawBar(x0, y, bw, 14f * s, parasite?.HealthFraction ?? 0f, ColAccent, "ЖИЗНЬ");
            y += 18f * s;
            if (_nearestBody != null)
            {
                float dist    = Vector3.Distance(parasite.transform.position, _nearestBody.transform.position);
                bool  inRange = dist <= 6f;
                string bName  = _nearestBody.bodyClass == NPCBody.BodyClass.Guard ? "ОХРАННИК" : "УЧЁНЫЙ";
                string lbl    = inRange ? $"[E готово]  {bName}  {dist:F1}u ◀" : $"Ближ. тело: {bName}  {dist:F1}u";
                DrawLabel(lbl, x0, y, inRange ? ColAccent : ColMuted, 11f * s);
                y += lh;
            }
        }

        y += 4f * s;
        if (aggro != null)
        {
            float al  = aggro.GlobalAlert;
            Color ac  = al < 0.35f ? new Color(0.35f, 0.8f, 0.35f) : al < 0.7f ? ColWarn : ColDanger;
            string lbl = al < 0.35f ? "тихо" : al < 0.7f ? "подозрение" : "ТРЕВОГА";
            DrawBar(x0, y, bw, 12f * s, al, ac, $"ТРЕВОГА  {lbl}"); y += 16f * s;
        }
        if (_camScanProgress > 0.05f)
        {
            float t = _camScanProgress;
            float timeLeft = (1f - t) * 0.8f;
            Color cc = Color.Lerp(new Color(0.9f, 0.85f, 0.1f), ColDanger, t);
            DrawBar(x0, y, bw, 11f * s, t, cc, $"КАМЕРА СКАНИРУЕТ  {timeLeft:F1}с"); y += 15f * s;
        }
        if (gm != null)
            DrawLabel($"{FormatTime(gm.PlayTime)}  ·  тел: {gm.BodiesUsed}", x0, y, new Color(0.45f, 0.45f, 0.5f, 0.8f), 11f * s);

        DrawObjective(s);
        DrawLabel("[E] захват/переход/выход  [Tab] выйти  [ЛКМ] стрельба (охранник)  [ПКМ] отвлечение  [F] взлом  [Shift] бег  [V] вид", px, Screen.height - 22f * s, new Color(0.4f, 0.4f, 0.45f, 0.6f), 10f * s);
    }

    private void DrawObjective(float s)
    {
        float ow = 300f * s;
        float ox = Screen.width - ow - 12f * s;
        float oy = 12f * s;
        float lh = 20f * s;

        float pz   = GetPlayerZ();
        int   step = pz < 32f ? 0 : pz < 65f ? 1 : 2;

        GUI.color = new Color(0f, 0f, 0f, 0.5f);
        GUI.DrawTexture(new Rect(ox, oy, ow, 118f * s), Texture2D.whiteTexture);
        GUI.color = ColAccent;
        GUI.DrawTexture(new Rect(ox + ow - 2f * s, oy, 2f * s, 118f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;

        DrawLabel("МАРШРУТ ПОБЕГА", ox + 8f * s, oy + 6f * s, ColAccent, 11f * s);

        string[] stepLabels = { "① ОХРАННИК → Боевой сектор", "② УЧЁНЫЙ → Лабораторная зона", "③ EVAC-7 — шлюз эвакуации" };
        Color[]  stepColors = { new Color(1f, 0.5f, 0.2f), new Color(0.35f, 0.6f, 1f), new Color(0.3f, 1f, 0.5f) };
        for (int i = 0; i < stepLabels.Length; i++)
        {
            bool   current = (i == step);
            Color  c       = current ? stepColors[i] : new Color(0.38f, 0.40f, 0.43f, 0.65f);
            string prefix  = current ? "▶ " : "   ";
            DrawLabel(prefix + stepLabels[i], ox + 8f * s, oy + 6f * s + lh * (i + 1), c, current ? 11f * s : 10f * s);
        }
        DrawLabel("ПКМ — отвлечение (учёный)", ox + 8f * s, oy + 6f * s + lh * 4f, new Color(0.5f, 0.7f, 0.5f, 0.7f), 10f * s);
    }

    // ── MINI MAP ────────────────────────────────────────────────────

    private void DrawMiniMap()
    {
        float s   = UiScale;
        float mw  = 150f * s;
        float mh  = 150f * s;
        float mx  = Screen.width  - mw - 12f * s;
        float my  = Screen.height - mh - 30f * s;

        // Facility spans roughly Z: -11 to 93 (length 104), X: -13 to 13 (width 26)
        const float worldZMin = -11f, worldZMax = 93f, worldZLen = 104f;
        const float worldXMin = -13f, worldXMax =  13f, worldXLen = 26f;

        // Background
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(mx, my, mw, mh), Texture2D.whiteTexture);

        // Zone color bands
        DrawMapZone(mx, my, mw, mh, 40f, 53f, worldZMin, worldZLen, new Color(0.7f, 0.08f, 0.04f, 0.18f)); // combat
        DrawMapZone(mx, my, mw, mh, 66f, 79f, worldZMin, worldZLen, new Color(0.08f, 0.15f, 0.6f, 0.18f)); // lab
        DrawMapZone(mx, my, mw, mh, 79f, 93f, worldZMin, worldZLen, new Color(0.08f, 0.5f,  0.2f, 0.2f));  // escape

        // Border
        GUI.color = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.4f);
        GUI.DrawTexture(new Rect(mx, my,         mw, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mx, my + mh,    mw, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mx,      my, 1f, mh),    Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mx + mw, my, 1f, mh),    Texture2D.whiteTexture);
        GUI.color = Color.white;

        // NPCs
        var bodies = Object.FindObjectsByType<NPCBody>(FindObjectsSortMode.None);
        foreach (var b in bodies)
        {
            Vector3 wp = b.transform.position;
            float px = mx + ((wp.x - worldXMin) / worldXLen) * mw;
            float pz = my + mh - ((wp.z - worldZMin) / worldZLen) * mh;
            Color dc = b.bodyClass == NPCBody.BodyClass.Guard ? new Color(1f, 0.2f, 0.1f) : new Color(0.25f, 0.5f, 1f);
            if (b.IsPossessed) dc = ColGold;
            float ds = b.IsPossessed ? 5f * s : 3f * s;
            GUI.color = dc;
            GUI.DrawTexture(new Rect(px - ds, pz - ds, ds * 2f, ds * 2f), Texture2D.whiteTexture);
        }

        // Parasite
        var parasite = ParasiteController.Instance;
        if (parasite != null && !parasite.IsPossessing)
        {
            Vector3 pp = parasite.transform.position;
            float px = mx + ((pp.x - worldXMin) / worldXLen) * mw;
            float pz = my + mh - ((pp.z - worldZMin) / worldZLen) * mh;
            float blink = (Mathf.Sin(Time.time * 8f) + 1f) * 0.5f;

            // Multi-layer marker so parasite reads as a distinct organic target, not just a dot.
            float dsOuter = 6f * s;
            float dsInner = 3.4f * s;
            GUI.color = new Color(0.12f, 1f, 0.62f, 0.16f + blink * 0.18f);
            GUI.DrawTexture(new Rect(px - dsOuter, pz - dsOuter, dsOuter * 2f, dsOuter * 2f), Texture2D.whiteTexture);
            GUI.color = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.76f + blink * 0.24f);
            GUI.DrawTexture(new Rect(px - dsInner, pz - dsInner, dsInner * 2f, dsInner * 2f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.32f, 0.18f, 0.8f + blink * 0.2f);
            float eye = 1.5f * s;
            GUI.DrawTexture(new Rect(px - eye * 0.5f, pz - eye * 0.5f, eye, eye), Texture2D.whiteTexture);
        }

        GUI.color = Color.white;

        // Label
        var st = new GUIStyle(_small) { fontSize = (int)(9f * s), alignment = TextAnchor.UpperLeft };
        st.normal.textColor = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.6f);
        GUI.Label(new Rect(mx + 3f * s, my + 2f * s, 80f * s, 16f * s), "MINIMAP", st);
    }

    private void DrawMapZone(float mx, float my, float mw, float mh, float z0, float z1, float worldZMin, float worldZLen, Color c)
    {
        float py0 = my + mh - ((z1 - worldZMin) / worldZLen) * mh;
        float py1 = my + mh - ((z0 - worldZMin) / worldZLen) * mh;
        GUI.color = c;
        GUI.DrawTexture(new Rect(mx, py0, mw, py1 - py0), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // ── NARRATIVE BANNER ────────────────────────────────────────────

    private void DrawBanner()
    {
        if (Time.time > _bannerUntil) return;
        float s    = UiScale;
        float age  = Time.time - _bannerShowAt;
        float life = _bannerUntil - Time.time;
        float a    = Mathf.Clamp01(age * 2.5f) * Mathf.Clamp01(life * 1.2f);

        float bw = 600f * s;
        float bx = (Screen.width - bw) * 0.5f;
        float by = Screen.height * 0.73f;
        float bh = 82f * s;

        GUI.color = new Color(0f, 0f, 0f, 0.75f * a);
        GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
        GUI.color = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.65f * a);
        GUI.DrawTexture(new Rect(bx, by, bw, 2f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var stTitle = new GUIStyle(_label) { fontSize = (int)(15f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        stTitle.normal.textColor = new Color(ColAccent.r, ColAccent.g, ColAccent.b, a);
        GUI.Label(new Rect(bx, by + 6f * s, bw, 24f * s), _bannerTitle, stTitle);

        var stBody = new GUIStyle(_label) { fontSize = (int)(11f * s), wordWrap = true, alignment = TextAnchor.UpperCenter };
        stBody.normal.textColor = new Color(ColMuted.r, ColMuted.g, ColMuted.b, a * 0.85f);
        GUI.Label(new Rect(bx + 12f * s, by + 30f * s, bw - 24f * s, 46f * s), _bannerBody, stBody);
    }

    // ── ZONE WARNING ────────────────────────────────────────────────

    private void DrawZoneWarning()
    {
        if (Time.time >= _warningUntil) return;
        float s     = UiScale;
        float alpha = Mathf.Min(1f, (_warningUntil - Time.time) * 2f);
        float pulse = (Mathf.Sin(Time.time * 14f) + 1f) * 0.5f;
        float ww    = 520f * s;
        float wx    = (Screen.width - ww) * 0.5f;
        float wy    = Screen.height * 0.13f;

        GUI.color = new Color(1f, 0.1f, 0.05f, 0.12f * alpha * pulse);
        GUI.DrawTexture(new Rect(wx, wy, ww, 44f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var st = new GUIStyle(_title) { fontSize = (int)(17f * s), alignment = TextAnchor.MiddleCenter };
        st.normal.textColor = new Color(1f, 0.28f, 0.08f, alpha);
        GUI.Label(new Rect(wx, wy + 6f * s, ww, 36f * s), "⚠  " + _zoneWarning, st);
    }

    // ── DATA LOG ────────────────────────────────────────────────────

    private void DrawDataLog()
    {
        if (Time.time >= _logUntil || string.IsNullOrEmpty(_logText)) return;
        float s    = UiScale;
        float life = _logUntil - Time.time;
        float a    = Mathf.Clamp01(life * 1.5f);
        float lw   = 390f * s;
        float lh   = 170f * s;
        float lx   = Screen.width - lw - 14f * s;
        float ly   = Screen.height * 0.37f;

        GUI.color = new Color(0.05f, 0.04f, 0f, 0.9f * a);
        GUI.DrawTexture(new Rect(lx, ly, lw, lh), Texture2D.whiteTexture);
        GUI.color = new Color(ColLog.r, ColLog.g, ColLog.b, a);
        GUI.DrawTexture(new Rect(lx, ly, lw, 2f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var hdr = new GUIStyle(_label) { fontSize = (int)(11f * s), fontStyle = FontStyle.Bold };
        hdr.normal.textColor = new Color(ColLog.r, ColLog.g, ColLog.b, a);
        GUI.Label(new Rect(lx + 8f * s, ly + 5f * s, lw - 16f * s, 18f * s), "[ ПЕРЕХВАЧЕННЫЙ ЖУРНАЛ ]", hdr);

        var bodyStyle = new GUIStyle(_small) { fontSize = (int)(10f * s), wordWrap = true };
        bodyStyle.normal.textColor = new Color(ColMuted.r, ColMuted.g, ColMuted.b, a * 0.9f);

        var clip = new Rect(lx + 8f * s, ly + 26f * s, lw - 16f * s, lh - 34f * s);
        GUI.BeginGroup(clip);
        GUI.Label(new Rect(0f, -_logScroll, clip.width, 500f * s), _logText, bodyStyle);
        GUI.EndGroup();

        if (GUI.Button(new Rect(lx + lw - 26f * s, ly + 4f * s, 22f * s, 18f * s), "✕"))
            _logUntil = 0f;
    }

    // ── HINT TICKER ─────────────────────────────────────────────────

    private void DrawHintTicker()
    {
        if (string.IsNullOrEmpty(_currentHint)) return;
        float s   = UiScale;
        float age = Time.time - (_nextHintTime - 22f);
        float a   = Mathf.Clamp01(age * 1.5f) * Mathf.Clamp01((22f - age) * 1.5f) * 0.5f;
        var st = new GUIStyle(_label) { fontSize = (int)(11f * s), alignment = TextAnchor.MiddleCenter };
        st.normal.textColor = new Color(0.55f, 0.58f, 0.62f, a);
        float tw = 420f * s;
        GUI.Label(new Rect((Screen.width - tw) * 0.5f, Screen.height - 42f * s, tw, 22f * s), _currentHint, st);
    }

    // ── GAME OVER ───────────────────────────────────────────────────

    private void DrawGameOver()
    {
        float s  = UiScale;
        DrawOverlay(new Color(0.06f, 0f, 0f, 0.90f));
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        DrawCentered("ПАРАЗИТ УНИЧТОЖЕН",                             cx, cy - 100f * s, ColDanger, 44f * s);
        DrawCentered(GameStateManager.Instance?.GameOverReason ?? "", cx, cy - 46f * s,  ColWarn,   17f * s);
        var gm = GameStateManager.Instance;
        if (gm != null)
            DrawCentered($"Время: {FormatTime(gm.PlayTime)}   ·   Тел использовано: {gm.BodiesUsed}", cx, cy + 4f * s, ColMuted, 15f * s);

        if (DrawCenteredButton("НАЧАТЬ ЗАНОВО", cx, cy + 66f * s, 210f * s, 46f * s, s))
            GameStateManager.Instance?.Restart();
    }

    // ── ESCAPED ─────────────────────────────────────────────────────

    private void DrawEscaped()
    {
        float s  = UiScale;
        DrawOverlay(new Color(0f, 0.08f, 0.05f, 0.90f));
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        DrawCentered("ПОБЕГ УДАЛСЯ",                       cx, cy - 110f * s, ColAccent, 46f * s);
        DrawCentered("Паразит покинул AXIOM-7.",           cx, cy - 55f * s,  ColMuted, 18f * s);

        var gm = GameStateManager.Instance;
        if (gm != null)
        {
            DrawCentered($"Время: {FormatTime(gm.PlayTime)}   ·   Тел: {gm.BodiesUsed}   ·   Очки: {gm.Score}", cx, cy - 14f * s, ColMuted, 15f * s);
            DrawCentered(gm.ScoreRating, cx, cy + 14f * s, ColGold, 20f * s);
        }

        DrawCentered("Планета не знает, что должна бояться.", cx, cy + 46f * s, new Color(0.45f, 0.55f, 0.48f, 0.75f), 13f * s);

        if (DrawCenteredButton("ЕЩЁ РАЗ", cx, cy + 80f * s, 200f * s, 46f * s, s))
            GameStateManager.Instance?.Restart();
    }

    // ── HELPERS ─────────────────────────────────────────────────────

    private float UiScale => Mathf.Clamp(Screen.height / 1080f, 0.78f, 1.4f);

    private void DrawBar(float x, float y, float w, float h, float fill, Color col, string lbl)
    {
        GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.9f);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        float fw = w * Mathf.Clamp01(fill);
        if (fw > 0f) { GUI.color = col; GUI.DrawTexture(new Rect(x, y, fw, h), Texture2D.whiteTexture); }
        GUI.color = Color.white;
        if (!string.IsNullOrEmpty(lbl))
        {
            var st = new GUIStyle(_small) { fontSize = (int)(h * 0.7f), alignment = TextAnchor.MiddleLeft };
            st.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            GUI.Label(new Rect(x + 4f, y, w, h), lbl, st);
        }
    }

    private void DrawLabel(string t, float x, float y, Color c, float sz)
    {
        var st = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(sz) };
        st.normal.textColor = c;
        GUI.Label(new Rect(x, y, 620f, 30f), t, st);
    }

    private void DrawCentered(string t, float cx, float y, Color c, float sz)
    {
        var st = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(sz), alignment = TextAnchor.MiddleCenter };
        st.normal.textColor = c;
        GUI.Label(new Rect(cx - 460f, y, 920f, sz * 1.65f), t, st);
    }

    private bool DrawCenteredButton(string t, float cx, float y, float w, float h, float s)
    {
        var st = new GUIStyle(_btn) { fontSize = Mathf.RoundToInt(16f * s) };
        return GUI.Button(new Rect(cx - w * 0.5f, y, w, h), t, st);
    }

    private void DrawOverlay(Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private string PhaseLabel(NPCBody.DegradationPhase p) => p switch
    {
        NPCBody.DegradationPhase.Healthy  => "норма",
        NPCBody.DegradationPhase.Tremor   => "тремор",
        NPCBody.DegradationPhase.Damaged  => "повреждено",
        NPCBody.DegradationPhase.Collapse => "коллапс",
        _ => "?"
    };

    private string FormatTime(float t)
    {
        int m = (int)(t / 60f); int sec = (int)(t % 60f);
        return $"{m:D2}:{sec:D2}";
    }

    // ── ACTION PANEL ────────────────────────────────────────────────

    private void DrawActionPanel()
    {
        float s  = UiScale;
        float pw = 296f * s;
        float px = 12f * s;
        float py = 236f * s;
        float lh = 16f * s;
        float x0 = px + 10f * s;

        var parasite = ParasiteController.Instance;
        if (parasite == null) return;

        string   header;
        string[] rows;

        if (parasite.HasPossessedBody)
        {
            var  body    = parasite.PossessedBody;
            bool isGuard = body.bodyClass == NPCBody.BodyClass.Guard;
            header = isGuard ? "ДЕЙСТВИЯ — ОХРАННИК" : "ДЕЙСТВИЯ — УЧЁНЫЙ";
            // E key line: show direct transfer hint if a body is within range, otherwise show exit
            string eLine = BuildELine(body);

            if (isGuard)
            {
                string camLine = _nearestCamera != null
                    ? $"F  ◀ КАМЕРА {Vector3.Distance(body.transform.position, _nearestCamera.transform.position):F1}u — ОТКЛЮЧИТЬ!"
                    : "F      Отключить камеру (подойди < 3.5u)";
                rows = new string[] {
                    "ЛКМ    Выстрел  авто-прицел  дальн:14  кд:1.2с",
                    camLine,
                    "Shift   Бег ×1.65  (тело деградирует быстрее)",
                    eLine };
            }
            else
            {
                string termLine = _nearestTerminal != null
                    ? $"F  ◀ ТЕРМИНАЛ {Vector3.Distance(body.transform.position, _nearestTerminal.transform.position):F1}u — ВЗЛОМАТЬ!"
                    : "F      Взломать терминал (подойди < 2.8u) — тревога ↓";
                termLine = BuildTerminalLine(body);
                rows = new string[] {
                    "ПКМ    Отвлечь — шар летит ВПЕРЁД  охрана идёт туда",
                    termLine,
                    "Shift   Бег ×1.65  (тело деградирует быстрее)",
                    eLine };
            }
        }
        else
        {
            header = "ПАРАЗИТ — ДЕЙСТВИЯ";
            string nearestLine;
            if (_nearestBody != null)
            {
                float  dist  = Vector3.Distance(parasite.transform.position, _nearestBody.transform.position);
                string bName = _nearestBody.bodyClass == NPCBody.BodyClass.Guard ? "ОХРАННИК" : "УЧЁНЫЙ";
                nearestLine  = dist <= 6f
                    ? $"[E готово!]  {bName}  {dist:F1}u  — нажми E!"
                    : $"Ближайшее:   {bName}  {dist:F1}u  (нужно < 6u)";
            }
            else nearestLine = "Нет живых тел поблизости";

            rows = new string[] {
                "E      Захватить тело (радиус 6u)",
                nearestLine,
                parasite.IsVulnerable ? "⚠  УЯЗВИМ — охранники тебя видят!" : "Охрана не видит тебя пока не уязвим" };
        }

        float ph = 14f * s + rows.Length * lh;
        GUI.color = new Color(0f, 0f, 0f, 0.52f);
        GUI.DrawTexture(new Rect(px, py, pw, ph), Texture2D.whiteTexture);
        GUI.color = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.32f);
        GUI.DrawTexture(new Rect(px, py, 2f * s, ph), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = py + 5f * s;
        DrawLabel(header, x0, y, new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.75f), 10f * s);
        y += lh;
        foreach (var row in rows)
        {
            bool danger = row.Contains("УЯЗВИМ") || row.Contains("⚠");
            bool ready  = row.Contains("[E готово") || row.Contains("◀ ПЕРЕХОД");
            Color c = danger ? ColDanger : ready ? ColAccent : new Color(0.78f, 0.80f, 0.84f, 0.82f);
            DrawLabel(row, x0, y, c, 10f * s);
            y += lh;
        }
    }

    // ── TUTORIAL TIP ────────────────────────────────────────────────

    private void DrawTutorialTip()
    {
        float playtime = GameStateManager.Instance?.PlayTime ?? 0f;
        if (playtime > 14f || _tutorialDone) return;

        float s     = UiScale;
        float alpha = Mathf.Clamp01(playtime * 2f) * Mathf.Clamp01((14f - playtime) * 0.7f);
        if (alpha < 0.02f) return;

        float tw = 510f * s;
        float th = 120f * s;
        float tx = (Screen.width - tw) * 0.5f;
        float ty = Screen.height * 0.32f;
        float lh = 19f * s;
        float x0 = tx + 14f * s;

        GUI.color = new Color(0f, 0.02f, 0.04f, 0.88f * alpha);
        GUI.DrawTexture(new Rect(tx, ty, tw, th), Texture2D.whiteTexture);
        GUI.color = new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.6f * alpha);
        GUI.DrawTexture(new Rect(tx, ty, tw, 2f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = ty + 7f * s;
        DrawLabel("КАК НАЧАТЬ", x0, y, new Color(ColAccent.r, ColAccent.g, ColAccent.b, alpha), 13f * s);
        y += lh;
        DrawLabel("E     — подойди к охраннику и нажми E чтобы захватить его тело", x0, y, new Color(0.88f, 0.9f, 0.93f, alpha * 0.92f), 10f * s); y += lh;
        DrawLabel("WASD  — движение в теле,  Shift — бег (ускоряет распад тела!)",   x0, y, new Color(0.88f, 0.9f, 0.93f, alpha * 0.92f), 10f * s); y += lh;
        DrawLabel("E     — перейти в тело рядом или выйти, если рядом никого нет", x0, y, new Color(1f, 0.75f, 0.3f, alpha * 0.92f), 10f * s); y += lh;
        DrawLabel("Цель: захвати ОХРАННИКА → Боевой сектор → УЧЁНОГО → Лаборатория → Выход", x0, y, new Color(0.5f, 0.9f, 0.55f, alpha * 0.85f), 10f * s);
    }

    // ── NEAREST BODY CACHE ───────────────────────────────────────────

    private void CacheNearestBody()
    {
        var parasite = ParasiteController.Instance;
        if (parasite == null) { _nearestBody = null; return; }

        if (parasite.HasPossessedBody)
        {
            // When possessing — find nearest transfer target (read from BodyPossession)
            var bp = parasite.GetComponent<BodyPossession>();
            _nearestBody = bp != null ? bp.NearestTransferTarget : null;
        }
        else
        {
            // When bare — find nearest body to possess
            NPCBody best = null;
            float bestDist = float.MaxValue;
            foreach (var b in Object.FindObjectsByType<NPCBody>(FindObjectsSortMode.None))
            {
                if (b == null || b.IsPossessed || b.CurrentHealth <= 0f) continue;
                float d = Vector3.Distance(parasite.transform.position, b.transform.position);
                if (d < bestDist) { bestDist = d; best = b; }
            }
            _nearestBody = best;
        }

        // Also scan for nearby interactables when possessing
        _nearestCamera   = null;
        _nearestTerminal = null;
        if (!parasite.HasPossessedBody) return;
        var body = parasite.PossessedBody;
        var bodyPos = body.transform.position;
        bool isGuard = body.bodyClass == NPCBody.BodyClass.Guard;
        if (isGuard)
        {
            float bd = 4f;
            foreach (var cam in Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(bodyPos, cam.transform.position);
                if (d < bd && !cam.IsDisabled) { bd = d; _nearestCamera = cam; }
            }
        }
        else
        {
            float bd = HackableTerminal.InteractionRange;
            foreach (var t in Object.FindObjectsByType<HackableTerminal>(FindObjectsSortMode.None))
            {
                if (t == null || t.IsHacked) continue;
                float d = t.DistanceTo(bodyPos);
                if (d < bd && !t.IsHacked) { bd = d; _nearestTerminal = t; }
            }
        }
    }

    private float GetPlayerZ()
    {
        var p = ParasiteController.Instance;
        if (p == null) return -99f;
        return p.ActivePosition.z;
    }

    private string BuildELine(NPCBody currentBody)
    {
        if (_nearestBody != null && currentBody != null)
        {
            float dist  = Vector3.Distance(currentBody.transform.position, _nearestBody.transform.position);
            string type = _nearestBody.bodyClass == NPCBody.BodyClass.Guard ? "ОХРАННИК" : "УЧЁНЫЙ";
            return $"E  ◀ ПЕРЕХОД → {type}  {dist:F1}u  (без уязвимости!)";
        }
        return "E      Выйти из тела  |  Tab — тоже выйти";
    }

    private string BuildTerminalLine(NPCBody currentBody)
    {
        if (_nearestTerminal == null || currentBody == null)
            return $"F      Взломать терминал (подойди < {HackableTerminal.InteractionRange:F1}u) — тревога ↓";

        float dist = _nearestTerminal.DistanceTo(currentBody.transform.position);
        if (dist <= HackableTerminal.InteractionRange)
            return $"F  ◀ ТЕРМИНАЛ {dist:F1}u — ВЗЛОМАТЬ!";

        return $"F      Терминал {dist:F1}u (подойди < {HackableTerminal.InteractionRange:F1}u)";
    }

    // ────────────────────────────────────────────────────────────────

    private void InitStyles()
    {
        if (_label != null) return;
        _label = new GUIStyle(GUI.skin.label); _label.normal.textColor = ColMuted; _label.fontSize = 14;
        _title = new GUIStyle(GUI.skin.label); _title.normal.textColor = ColAccent; _title.fontSize = 28; _title.fontStyle = FontStyle.Bold;
        _btn   = new GUIStyle(GUI.skin.button); _btn.fontSize = 16;
        _small = new GUIStyle(GUI.skin.label); _small.normal.textColor = ColMuted; _small.fontSize = 11;
        _mono  = new GUIStyle(GUI.skin.label); _mono.normal.textColor = ColMuted; _mono.fontSize = 12;
    }
}
