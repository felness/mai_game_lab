using UnityEngine;

public class FacilityEnvironment : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Object.FindFirstObjectByType<FacilityEnvironment>() != null) return;
        new GameObject("[FacilityEnvironment]").AddComponent<FacilityEnvironment>();
    }

    private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int PropEmission  = Shader.PropertyToID("_EmissionColor");
    private static readonly int PropMetallic  = Shader.PropertyToID("_Metallic");
    private static readonly int PropSmooth    = Shader.PropertyToID("_Smoothness");

    private void Awake()
    {
        DisableSceneCamera();
        BuildFacility();
        SetupLighting();
        SpawnEntities();
        SetupCameras();
    }

    private void DisableSceneCamera()
    {
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            cam.gameObject.SetActive(false);
    }

    // --------------------------------------------------  LAYOUT
    //
    //  [Entry Hall]  →  [Corridor 1]  →  [Combat Zone]  →  [Corridor 2]  →  [Lab Zone]  →  [Escape Room]
    //     Z = 0              Z = 20             Z = 40              Z = 58            Z = 72          Z = 86
    //
    // --------------------------------------------------

    private void BuildFacility()
    {
        var root = new GameObject("FacilityGeometry");

        // floors
        BuildRoom(root, Vector3.zero,                 new Vector3(22f, 0.5f, 22f), MatFloor(new Color(0.14f, 0.14f, 0.16f)), "EntryHall");
        BuildRoom(root, new Vector3(0f, 0f, 21f),     new Vector3(5f, 0.5f, 18f),  MatFloor(new Color(0.12f, 0.12f, 0.14f)), "Corridor1");
        BuildRoom(root, new Vector3(0f, 0f, 40f),     new Vector3(26f, 0.5f, 26f), MatFloor(new Color(0.18f, 0.08f, 0.08f)), "CombatZone");
        BuildRoom(root, new Vector3(0f, 0f, 58f),     new Vector3(5f, 0.5f, 18f),  MatFloor(new Color(0.12f, 0.12f, 0.14f)), "Corridor2");
        BuildRoom(root, new Vector3(0f, 0f, 72f),     new Vector3(22f, 0.5f, 22f), MatFloor(new Color(0.08f, 0.1f, 0.18f)),  "LabZone");
        BuildRoom(root, new Vector3(0f, 0f, 86f),     new Vector3(14f, 0.5f, 14f), MatFloor(new Color(0.06f, 0.14f, 0.1f)),  "EscapeRoom");

        // Continuous side walls spanning the whole facility (no cross-walls blocking corridors)
        // Facility runs Z = -11 to Z = 93, total depth 104
        float wallH   = 3.5f;
        float wallT   = 0.6f;
        float facLen  = 104f;
        float facCentZ = 41f;
        var wallMat = MatWall();
        // East boundary
        SpawnWall(root, new Vector3( 13f, wallH * 0.5f, facCentZ), new Vector3(wallT, wallH, facLen), wallMat, "East");
        // West boundary
        SpawnWall(root, new Vector3(-13f, wallH * 0.5f, facCentZ), new Vector3(wallT, wallH, facLen), wallMat, "West");
        // South cap (Entry)
        SpawnWall(root, new Vector3(0f, wallH * 0.5f, -11.3f), new Vector3(26f, wallH, wallT), wallMat, "South");
        // North cap (Escape)
        SpawnWall(root, new Vector3(0f, wallH * 0.5f, 93f),  new Vector3(16f, wallH, wallT), wallMat, "North");

        // Corridor pinch walls (narrow the opening to 5 units)
        float corrX = 2.5f;  // half of 5-unit corridor
        float halfExtra = 13f - corrX;
        // Corridor 1 pinch (Z ≈ 11 to 30)
        SpawnWall(root, new Vector3( (corrX + halfExtra * 0.5f), wallH * 0.5f, 21f), new Vector3(halfExtra, wallH, 18f), wallMat, "Corr1_PinchE");
        SpawnWall(root, new Vector3(-(corrX + halfExtra * 0.5f), wallH * 0.5f, 21f), new Vector3(halfExtra, wallH, 18f), wallMat, "Corr1_PinchW");
        // Corridor 2 pinch (Z ≈ 49 to 67)
        SpawnWall(root, new Vector3( (corrX + halfExtra * 0.5f), wallH * 0.5f, 58f), new Vector3(halfExtra, wallH, 18f), wallMat, "Corr2_PinchE");
        SpawnWall(root, new Vector3(-(corrX + halfExtra * 0.5f), wallH * 0.5f, 58f), new Vector3(halfExtra, wallH, 18f), wallMat, "Corr2_PinchW");

        // zone marking strips
        BuildStrip(root, new Vector3(0f, 0.26f, 40f), new Vector3(26f, 0.05f, 26f), new Color(0.9f, 0.12f, 0.05f, 0.6f), new Color(0.9f, 0.12f, 0.05f) * 1.5f);
        BuildStrip(root, new Vector3(0f, 0.26f, 72f), new Vector3(22f, 0.05f, 22f), new Color(0.1f, 0.3f, 0.9f, 0.6f),  new Color(0.1f, 0.3f, 0.9f) * 1.5f);

        // obstacles & crates
        PlaceCrates(root, Vector3.zero,             22f, 4);
        PlaceCrates(root, new Vector3(0f, 0f, 40f), 26f, 5);
        PlaceCrates(root, new Vector3(0f, 0f, 72f), 22f, 4);

        // zone trigger colliders
        AddZoneTrigger(new Vector3(0f, 1f, 40f), new Vector3(26f, 3f, 26f), ZoneController.ZoneType.GuardOnly,     "Боевой сектор");
        AddZoneTrigger(new Vector3(0f, 1f, 72f), new Vector3(22f, 3f, 22f), ZoneController.ZoneType.ScientistOnly, "Лабораторная зона");
        AddZoneTrigger(new Vector3(0f, 1f, 86f), new Vector3(14f, 3f, 14f), ZoneController.ZoneType.Escape,        "Шлюз эвакуации");

        // escape point
        var escapePt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        escapePt.name = "EscapePoint";
        escapePt.transform.position = new Vector3(0f, 0.5f, 86f);
        escapePt.transform.localScale = new Vector3(2.5f, 0.1f, 2.5f);
        Object.Destroy(escapePt.GetComponent<Collider>());
        var epColl = escapePt.AddComponent<CapsuleCollider>();
        epColl.isTrigger = true;
        epColl.radius = 1.25f;
        epColl.height = 2f;
        ApplyMat(escapePt, new Color(0.2f, 1f, 0.5f, 0.8f), new Color(0.2f, 1f, 0.5f) * 3f, true);
        escapePt.AddComponent<EscapePoint>();

        // visual pillar at escape
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(pillar.GetComponent<Collider>());
        pillar.transform.position = new Vector3(0f, 3f, 86f);
        pillar.transform.localScale = new Vector3(0.3f, 3f, 0.3f);
        ApplyMat(pillar, new Color(0.2f, 1f, 0.5f, 1f), new Color(0.2f, 1f, 0.5f) * 4f, false);

        // zone sign lights
        PlaceZoneLight(new Vector3(0f, 3.5f, 40f), new Color(1f, 0.15f, 0.05f), 10f, "CombatLight");
        PlaceZoneLight(new Vector3(0f, 3.5f, 72f), new Color(0.1f, 0.3f, 1f),  10f, "LabLight");
        PlaceZoneLight(new Vector3(0f, 3.5f, 86f), new Color(0.2f, 1f, 0.5f),   8f, "EscapeLight");
    }

    private void BuildRoom(GameObject root, Vector3 center, Vector3 size, Material mat, string name)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor_" + name;
        floor.transform.SetParent(root.transform);
        floor.transform.position = new Vector3(center.x, center.y, center.z);
        floor.transform.localScale = size;
        floor.GetComponent<Renderer>().material = mat;
    }

    private void BuildWalls(GameObject root, Vector3 center, float w, float d, string tag)
    {
        float wh = 3.5f;
        float wallT = 0.6f;
        var mat = MatWall();
        SpawnWall(root, center + new Vector3(0f, wh * 0.5f, d * 0.5f),  new Vector3(w + wallT, wh, wallT), mat, tag + "_N");
        SpawnWall(root, center + new Vector3(0f, wh * 0.5f, -d * 0.5f), new Vector3(w + wallT, wh, wallT), mat, tag + "_S");
        SpawnWall(root, center + new Vector3(w * 0.5f, wh * 0.5f, 0f),  new Vector3(wallT, wh, d), mat, tag + "_E");
        SpawnWall(root, center + new Vector3(-w * 0.5f, wh * 0.5f, 0f), new Vector3(wallT, wh, d), mat, tag + "_W");
    }

    private void BuildCorridorWalls(GameObject root, Vector3 center, float w, float d, string tag)
    {
        float wh = 3.5f;
        float wallT = 0.5f;
        var mat = MatWall();
        SpawnWall(root, center + new Vector3(w * 0.5f, wh * 0.5f, 0f),  new Vector3(wallT, wh, d), mat, tag + "_E");
        SpawnWall(root, center + new Vector3(-w * 0.5f, wh * 0.5f, 0f), new Vector3(wallT, wh, d), mat, tag + "_W");
    }

    private void SpawnWall(GameObject root, Vector3 pos, Vector3 scale, Material mat, string name)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall_" + name;
        wall.transform.SetParent(root.transform);
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().material = mat;
    }

    private void BuildStrip(GameObject root, Vector3 pos, Vector3 scale, Color baseColor, Color emit)
    {
        var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "ZoneStrip";
        strip.transform.SetParent(root.transform);
        strip.transform.position = pos;
        strip.transform.localScale = scale;
        Object.Destroy(strip.GetComponent<Collider>());
        ApplyMat(strip, baseColor, emit, true);
    }

    private void PlaceCrates(GameObject root, Vector3 center, float roomSize, int count)
    {
        float r = roomSize * 0.38f;
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f;
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * r, 0.4f, Mathf.Sin(angle) * r);
            float s = Random.Range(0.6f, 1.1f);
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Crate";
            crate.transform.SetParent(root.transform);
            crate.transform.position = pos;
            crate.transform.localScale = Vector3.one * s;
            crate.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            ApplyMat(crate, new Color(0.3f, 0.25f, 0.18f), Color.black, false);
        }
    }

    private void AddZoneTrigger(Vector3 pos, Vector3 size, ZoneController.ZoneType type, string zoneName)
    {
        var go = new GameObject("ZoneTrigger_" + zoneName);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider>();
        col.size = size;
        col.isTrigger = true;
        var zc = go.AddComponent<ZoneController>();
        zc.zoneType = type;
        zc.zoneName = zoneName;
    }

    private void PlaceZoneLight(Vector3 pos, Color color, float intensity, string name, bool flicker = false)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var light = go.AddComponent<Light>();
        light.type      = LightType.Point;
        light.color     = color;
        light.intensity = intensity;
        light.range     = 14f;
        if (flicker) go.AddComponent<AlertFlickerLight>();
    }

    // --------------------------------------------------  ENTITIES

    private void SpawnEntities()
    {
        // Parasite (player true form)
        var pGO = new GameObject("Parasite");
        pGO.transform.position = new Vector3(0f, 1f, -6f);
        pGO.AddComponent<SphereCollider>().radius = 0.25f;
        var pRb = pGO.AddComponent<Rigidbody>();
        pRb.useGravity = false;
        // Visual pivot for parasite
        var pPivot = new GameObject("VisualPivot");
        pPivot.transform.SetParent(pGO.transform, false);
        var pVis = pPivot.AddComponent<HostVisualDetail>();
        pVis.entityType = HostVisualDetail.EntityType.Parasite;
        pGO.AddComponent<ParasiteController>();
        pGO.AddComponent<BodyPossession>();
        pGO.tag = "Player";

        // Guards: 1 Entry, 2 Combat, 1 Lab (patrols near the door to EVAC)
        SpawnNPC(new Vector3( 5f, 1f,  2f),  NPCBody.BodyClass.Guard,     "Guard_Entry");
        SpawnNPC(new Vector3(-5f, 1f, 38f),  NPCBody.BodyClass.Guard,     "Guard_Combat1");
        SpawnNPC(new Vector3( 5f, 1f, 42f),  NPCBody.BodyClass.Guard,     "Guard_Combat2");
        SpawnNPC(new Vector3( 3f, 1f, 76f),  NPCBody.BodyClass.Guard,     "Guard_Lab");

        // Scientists: 2 Entry, 1 Combat (key!), 2 Lab
        SpawnNPC(new Vector3(-5f, 1f,  2f),  NPCBody.BodyClass.Scientist, "Scientist_Entry1");
        SpawnNPC(new Vector3( 2f, 1f, -5f),  NPCBody.BodyClass.Scientist, "Scientist_Entry2");
        // Z=25 places this scientist just OUTSIDE the GuardOnly zone (which starts at Z=27).
        // Possessing them won't trigger a zone violation on the Rigidbody wake event.
        SpawnNPC(new Vector3( 0f, 1f, 25f),  NPCBody.BodyClass.Scientist, "Scientist_Combat");
        SpawnNPC(new Vector3(-4f, 1f, 71f),  NPCBody.BodyClass.Scientist, "Scientist_Lab1");
        SpawnNPC(new Vector3( 4f, 1f, 74f),  NPCBody.BodyClass.Scientist, "Scientist_Lab2");

        // Security cameras (+1 in corridor 1 and corridor 2)
        SpawnCamera(new Vector3( 10f, 2.8f,  5f),  new Vector3(0f, -90f,  0f), "Cam_Entry1");
        SpawnCamera(new Vector3(-10f, 2.8f, -3f),  new Vector3(0f,  90f,  0f), "Cam_Entry2");
        SpawnCamera(new Vector3(  0f, 2.8f, 21f),  new Vector3(0f, 180f,  0f), "Cam_Corr1");
        SpawnCamera(new Vector3( 11f, 2.8f, 40f),  new Vector3(0f, -90f,  0f), "Cam_Combat1");
        SpawnCamera(new Vector3(-11f, 2.8f, 44f),  new Vector3(0f,  90f,  0f), "Cam_Combat2");
        SpawnCamera(new Vector3(  0f, 2.8f, 58f),  new Vector3(0f,   0f,  0f), "Cam_Corr2");
        SpawnCamera(new Vector3(  9f, 2.8f, 72f),  new Vector3(0f, -90f,  0f), "Cam_Lab1");
        SpawnCamera(new Vector3( -9f, 2.8f, 68f),  new Vector3(0f,  90f,  0f), "Cam_Lab2");

        // Data logs scattered around
        SpawnDataLog(new Vector3(-7f, 0.3f,  6f),  0); // Entry Hall
        SpawnDataLog(new Vector3( 8f, 0.3f, 38f),  1); // Before Combat Zone
        SpawnDataLog(new Vector3(-3f, 0.3f, 44f),  2); // Combat Zone
        SpawnDataLog(new Vector3( 6f, 0.3f, 68f),  3); // Lab Zone entrance
        SpawnDataLog(new Vector3( 0f, 0.3f, 84f),  4); // Near escape

        // Furniture
        SpawnFurniture(root: null);
    }

    private void SpawnCamera(Vector3 pos, Vector3 euler, string name)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        go.AddComponent<SecurityCamera>();
    }

    private void SpawnDataLog(Vector3 pos, int index)
    {
        var go = new GameObject($"DataLog_{index}");
        go.transform.position = pos;
        var dl = go.AddComponent<DataLog>();
        dl.logIndex = index;
    }

    private void SpawnFurniture(GameObject root)
    {
        var fRoot = new GameObject("Furniture");

        // Lab tables
        PlaceTable(fRoot, new Vector3(-6f, 0.5f, 70f),  new Vector3(3f, 0.6f, 1.2f), new Color(0.7f, 0.75f, 0.85f));
        PlaceTable(fRoot, new Vector3( 6f, 0.5f, 72f),  new Vector3(3f, 0.6f, 1.2f), new Color(0.7f, 0.75f, 0.85f));
        PlaceTable(fRoot, new Vector3( 0f, 0.5f, 74f),  new Vector3(1.2f, 0.6f, 3f), new Color(0.7f, 0.75f, 0.85f));
        PlaceTable(fRoot, new Vector3(-5f, 0.5f, 76f),  new Vector3(2f, 0.6f, 1f),   new Color(0.65f, 0.7f, 0.80f));

        // Security desk + cover barricades in Combat Zone
        PlaceTable(fRoot, new Vector3( 0f, 0.55f, 32f), new Vector3(4f, 0.9f, 1.6f), new Color(0.2f, 0.2f, 0.22f));
        PlaceCoverBlock(fRoot, new Vector3(-7f, 0.5f, 40f), new Vector3(1.8f, 0.9f, 0.6f));  // left barricade
        PlaceCoverBlock(fRoot, new Vector3( 7f, 0.5f, 40f), new Vector3(1.8f, 0.9f, 0.6f));  // right barricade
        PlaceCoverBlock(fRoot, new Vector3( 0f, 0.5f, 46f), new Vector3(0.6f, 0.9f, 3.0f));  // center barricade
        PlaceCoverBlock(fRoot, new Vector3(-4f, 0.5f, 44f), new Vector3(2.0f, 0.7f, 0.6f));  // angled cover

        // Entry desks
        PlaceTable(fRoot, new Vector3(-7f, 0.4f, -2f), new Vector3(2f, 0.7f, 1f), new Color(0.28f, 0.22f, 0.18f));
        PlaceTable(fRoot, new Vector3( 7f, 0.4f,  4f), new Vector3(2f, 0.7f, 1f), new Color(0.28f, 0.22f, 0.18f));
        PlaceTable(fRoot, new Vector3( 0f, 0.4f,  6f), new Vector3(1.2f, 0.5f, 2.4f), new Color(0.24f, 0.20f, 0.16f));

        // Terminals (hackable — HackableTerminal added in PlaceTerminal)
        PlaceTerminal(fRoot, new Vector3(-6f, 1.2f, 70.6f));
        PlaceTerminal(fRoot, new Vector3( 6f, 1.2f, 72.6f));
        PlaceTerminal(fRoot, new Vector3( 0f, 1.2f, 32.9f));
    }

    private void PlaceTable(GameObject root, Vector3 pos, Vector3 scale, Color color)
    {
        var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
        t.name = "Table";
        if (root) t.transform.SetParent(root.transform);
        t.transform.position   = pos;
        t.transform.localScale = scale;
        ApplyMat(t, color, Color.black, false);
    }

    private void PlaceCoverBlock(GameObject root, Vector3 pos, Vector3 scale)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = "CoverBarricade";
        if (root) b.transform.SetParent(root.transform);
        b.transform.position   = pos;
        b.transform.localScale = scale;
        ApplyMat(b, new Color(0.22f, 0.20f, 0.16f), Color.black, false);
    }

    private void PlaceTerminal(GameObject root, Vector3 pos)
    {
        var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.name = "Terminal";
        if (root) screen.transform.SetParent(root.transform);
        screen.transform.position   = pos;
        screen.transform.localScale = new Vector3(1.15f, 0.7f, 0.08f);
        Object.Destroy(screen.GetComponent<Collider>());
        Color sc = new Color(0.1f, 0.8f, 0.5f);
        ApplyMat(screen, sc * 0.4f, sc * 3f, false);
        screen.AddComponent<HackableTerminal>();

        var light = new GameObject("TermLight");
        light.transform.SetParent(screen.transform, false);
        light.transform.localPosition = Vector3.forward * 0.35f;
        var l = light.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = sc;
        l.intensity = 0.8f;
        l.range = 2.5f;
    }

    private void SpawnNPC(Vector3 pos, NPCBody.BodyClass bodyClass, string name)
    {
        var go = new GameObject(name);
        go.transform.position = pos;

        var rb = go.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        var col = go.AddComponent<CapsuleCollider>();
        col.height = 1.8f;
        col.radius = 0.35f;
        col.center = Vector3.up * 0.9f;

        // VisualPivot child: walk animation and tremor operate on this, not physics root
        var pivot = new GameObject("VisualPivot");
        pivot.transform.SetParent(go.transform, false);
        var vis = pivot.AddComponent<HostVisualDetail>();
        vis.entityType = bodyClass == NPCBody.BodyClass.Guard
            ? HostVisualDetail.EntityType.Guard
            : HostVisualDetail.EntityType.Scientist;

        // Behavioral components — PBC and Degradation disabled until possessed
        go.AddComponent<NPC_AI>();
        go.AddComponent<NPC_WalkAnimation>();

        var deg = go.AddComponent<BodyDegradation>();
        deg.enabled = false;

        var pbc = go.AddComponent<PossessedBodyController>();
        pbc.enabled = false;

        // NPCBody added LAST so its Awake() can find all sibling components above
        var body = go.AddComponent<NPCBody>();
        body.bodyClass = bodyClass;

        // Distraction only for scientists
        if (bodyClass == NPCBody.BodyClass.Scientist)
            go.AddComponent<DistractionAbility>();

        // World-space indicators (rings, crown, badge)
        go.AddComponent<BodyIndicator>();
    }

    // --------------------------------------------------  CAMERAS

    private void SetupCameras()
    {
        // Top-down camera
        var tdGO = new GameObject("TopDownCamera");
        tdGO.transform.position = new Vector3(0f, 22f, -4f);
        tdGO.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
        var tdCam = tdGO.AddComponent<Camera>();
        tdCam.tag = "MainCamera";
        tdCam.fieldOfView = 60f;
        tdGO.AddComponent<AudioListener>();
        tdGO.AddComponent<CameraRig>();

        // First-person camera
        var fpGO = new GameObject("FirstPersonCamera");
        fpGO.transform.position = new Vector3(0f, 1.8f, 0f);
        var fpCam = fpGO.AddComponent<Camera>();
        fpCam.fieldOfView = 80f;
        fpGO.AddComponent<AudioListener>().enabled = false;
        fpGO.AddComponent<FirstPersonLook>().enabled = false;
        fpGO.SetActive(false);

        // GameplayModeController
        var gmcGO = new GameObject("[GameplayModeController]");
        var gmc = gmcGO.AddComponent<GameplayModeController>();
        gmc.Init(tdCam, fpCam);

        // Procedural audio system
        var audioGO = new GameObject("[GameAudio]");
        audioGO.AddComponent<ProceduralAmbience>();

        // Core singletons (ensure they exist)
        _ = NarrativeSystem.Instance;
        _ = AggressionSystem.Instance;
        _ = GameStateManager.Instance;

        // Show opening narrative after a short delay
        var narrator = new GameObject("[NarratorDelayed]");
        narrator.AddComponent<DelayedNarrative>();
    }

    private void SetupLighting()
    {
        RenderSettings.ambientLight = new Color(0.06f, 0.06f, 0.08f);
        RenderSettings.fogColor     = new Color(0.04f, 0.04f, 0.06f);
        RenderSettings.fog          = true;
        RenderSettings.fogMode      = FogMode.Linear;
        RenderSettings.fogStartDistance = 20f;
        RenderSettings.fogEndDistance   = 70f;

        var sun = new GameObject("SunLight");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(0.5f, 0.45f, 0.6f);
        l.intensity = 0.4f;
        sun.transform.rotation = Quaternion.Euler(42f, -30f, 0f);

        // corridor accent lights — some flicker on alert
        PlaceZoneLight(new Vector3(0f, 3f,  0f),  new Color(0.6f, 0.6f, 0.7f), 4f, "EntryLight",  flicker: true);
        PlaceZoneLight(new Vector3(0f, 3f, 21f),  new Color(0.5f, 0.5f, 0.6f), 3f, "Corr1Light",  flicker: true);
        PlaceZoneLight(new Vector3(0f, 3f, 58f),  new Color(0.5f, 0.5f, 0.6f), 3f, "Corr2Light",  flicker: true);
    }

    // --------------------------------------------------  MATERIALS

    private Material MatFloor(Color color)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty(PropBaseColor)) mat.SetColor(PropBaseColor, color);
        if (mat.HasProperty(PropMetallic))  mat.SetFloat(PropMetallic, 0.6f);
        if (mat.HasProperty(PropSmooth))    mat.SetFloat(PropSmooth, 0.45f);
        return mat;
    }

    private Material MatWall()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty(PropBaseColor)) mat.SetColor(PropBaseColor, new Color(0.16f, 0.16f, 0.2f));
        if (mat.HasProperty(PropMetallic))  mat.SetFloat(PropMetallic, 0.4f);
        if (mat.HasProperty(PropSmooth))    mat.SetFloat(PropSmooth, 0.3f);
        return mat;
    }

    private void ApplyMat(GameObject go, Color baseColor, Color emission, bool transparent)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty(PropBaseColor)) mat.SetColor(PropBaseColor, baseColor);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty(PropEmission)) mat.SetColor(PropEmission, emission);
        if (transparent)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }
        go.GetComponent<Renderer>().material = mat;
    }
}
