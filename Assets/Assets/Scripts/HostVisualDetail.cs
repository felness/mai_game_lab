using UnityEngine;

[DefaultExecutionOrder(-200)]
public class HostVisualDetail : MonoBehaviour
{
    public enum EntityType { Parasite, Guard, Scientist, NPC_Generic }
    [SerializeField] public EntityType entityType = EntityType.NPC_Generic;

    private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int PropEmission  = Shader.PropertyToID("_EmissionColor");
    private static readonly int PropMetallic  = Shader.PropertyToID("_Metallic");
    private static readonly int PropSmooth    = Shader.PropertyToID("_Smoothness");
    private static readonly int PropSurface   = Shader.PropertyToID("_Surface");

    private void Start()
    {
        switch (entityType)
        {
            case EntityType.Parasite:    BuildParasite();  break;
            case EntityType.Guard:       BuildGuard();     break;
            case EntityType.Scientist:   BuildScientist(); break;
            default:                     BuildGeneric();   break;
        }
    }

    // ---- PARASITE ----
    private void BuildParasite()
    {
        BuildPixelOctopusParasite();
        gameObject.AddComponent<ParasiteAnimator>();
        return;
        // Core — asymmetric elongated mass
        var core = AddPart(PrimitiveType.Sphere, new Vector3(0f, 0.32f, 0.04f), new Vector3(0.38f, 0.28f, 0.52f));
        ApplyLitMat(core, new Color(0.03f, 0.10f, 0.07f), new Color(0.04f, 0.48f, 0.22f) * 0.9f, 0.85f, 0.92f);

        var lobe = AddPart(PrimitiveType.Sphere, new Vector3(-0.08f, 0.26f, -0.10f), new Vector3(0.22f, 0.18f, 0.28f));
        ApplyLitMat(lobe, new Color(0.04f, 0.13f, 0.09f), new Color(0.05f, 0.38f, 0.18f) * 0.6f, 0.7f, 0.88f);

        // Outer gel membranes — two overlapping translucent shells
        var gel1 = AddPart(PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0f), new Vector3(0.64f, 0.44f, 0.74f));
        ApplyTransparentMat(gel1, new Color(0.10f, 0.85f, 0.48f, 0.16f), new Color(0.06f, 1f, 0.5f) * 1.3f);

        var gel2 = AddPart(PrimitiveType.Sphere, new Vector3(0.04f, 0.30f, 0.06f), new Vector3(0.52f, 0.36f, 0.62f));
        ApplyTransparentMat(gel2, new Color(0.05f, 0.55f, 0.30f, 0.10f), new Color(0.04f, 0.72f, 0.36f) * 1.0f);

        // Inner organs visible through membrane
        float[] ox = {0.08f,-0.07f, 0.02f}; float[] oy = {0.38f,0.28f,0.43f};
        float[] oz = {0.05f, 0.0f,-0.06f}; float[] os = {0.10f,0.08f,0.07f};
        for (int i = 0; i < 3; i++)
        {
            var organ = AddPart(PrimitiveType.Sphere, new Vector3(ox[i],oy[i],oz[i]), Vector3.one*os[i]);
            ApplyLitMat(organ, new Color(0.08f,0.5f,0.28f), new Color(0.1f,0.95f,0.45f)*(1.8f+i*0.5f), 0.4f, 0.95f);
        }

        // 14 tentacles of varying size and angle
        int tc = 14;
        for (int i = 0; i < tc; i++)
        {
            float a   = i/(float)tc * Mathf.PI*2f + (i%3)*0.22f;
            float r   = 0.20f + Mathf.Sin(i*2.3f)*0.04f;
            float len = 0.12f + Mathf.Abs(Mathf.Sin(i*1.9f))*0.14f;
            float yy  = 0.18f + Mathf.Sin(i*0.8f)*0.08f;
            var t = AddPart(PrimitiveType.Capsule,
                new Vector3(Mathf.Cos(a)*r, yy, Mathf.Sin(a)*r*1.1f),
                new Vector3(0.036f+Mathf.Sin(i)*0.007f, len, 0.036f));
            t.transform.localRotation = Quaternion.Euler(
                28f+Mathf.Sin(a)*18f, a*Mathf.Rad2Deg, Mathf.Cos(a)*26f);
            float al = 0.35f+Mathf.Sin(i*1.3f)*0.15f;
            ApplyTransparentMat(t, new Color(0.02f,0.06f,0.04f,al),
                new Color(0.04f,0.28f,0.14f)*(0.4f+Mathf.Sin(i)*0.2f));
        }

        // 4 asymmetric dorsal spines
        float[] spX={0f,0.06f,-0.05f,0.03f}; float[] spZ={-0.14f,-0.08f,-0.18f,0.04f};
        float[] spRx={58f,50f,65f,45f};
        for (int i = 0; i < 4; i++)
        {
            var sp = AddPart(PrimitiveType.Capsule,
                new Vector3(spX[i],0.50f+i*0.04f,spZ[i]),
                new Vector3(0.055f,0.16f+i*0.02f,0.055f));
            sp.transform.localRotation = Quaternion.Euler(spRx[i],i*22f,spX[i]*80f);
            ApplyLitMat(sp, new Color(0.05f,0.18f,0.10f), new Color(0.06f,0.55f,0.26f)*0.7f, 0.5f,0.78f);
        }

        // Eyes: 1 large red + 2 small amber/yellow
        var eyeMain = AddPart(PrimitiveType.Sphere, new Vector3(0f,0.40f,0.22f), new Vector3(0.13f,0.11f,0.08f));
        ApplyLitMat(eyeMain, new Color(0.9f,0.18f,0.08f), new Color(1f,0.2f,0.08f)*5.5f, 0.05f,0.98f);

        var eyeL = AddPart(PrimitiveType.Sphere, new Vector3(-0.12f,0.36f,0.18f), new Vector3(0.07f,0.06f,0.05f));
        ApplyLitMat(eyeL, new Color(1f,0.65f,0.1f), new Color(1f,0.6f,0.1f)*4f, 0.05f,0.98f);

        var eyeR = AddPart(PrimitiveType.Sphere, new Vector3(0.10f,0.34f,0.20f), new Vector3(0.055f,0.05f,0.04f));
        ApplyLitMat(eyeR, new Color(0.75f,0.9f,0.2f), new Color(0.8f,1f,0.2f)*3.5f, 0.05f,0.98f);

        // 3 mandibles
        float[,] md = {{-0.10f,0.26f,0.22f,18f,-28f,26f},{0.10f,0.26f,0.22f,18f,28f,-26f},{0f,0.22f,0.25f,24f,0f,0f}};
        for (int i = 0; i < 3; i++)
        {
            var m = AddPart(PrimitiveType.Capsule,
                new Vector3(md[i,0],md[i,1],md[i,2]),
                new Vector3(0.034f,0.10f,0.034f));
            m.transform.localRotation = Quaternion.Euler(md[i,3],md[i,4],md[i,5]);
            ApplyLitMat(m, new Color(0.08f,0.22f,0.12f), new Color(0.06f,0.4f,0.18f)*0.6f, 0.5f,0.65f);
        }

        // 5 bioluminescent surface nodes
        float[,] np = {{0.14f,0.38f,0.06f},{-0.12f,0.44f,-0.04f},{0.02f,0.50f,0.08f},{-0.06f,0.30f,0.14f},{0.10f,0.28f,-0.08f}};
        for (int i = 0; i < 5; i++)
        {
            var nd = AddPart(PrimitiveType.Sphere, new Vector3(np[i,0],np[i,1],np[i,2]), Vector3.one*0.044f);
            ApplyLitMat(nd, new Color(0.3f,1f,0.6f), new Color(0.2f,1f,0.5f)*(4f+i*0.7f), 0.1f,0.99f);
        }

        // Attach floating pulse animation
        gameObject.AddComponent<ParasiteAnimator>();
    }

    private void BuildPixelOctopusParasite()
    {
        Color body = new Color(0.05f, 0.65f, 0.38f);
        Color dark = new Color(0.02f, 0.18f, 0.12f);
        Color glow = new Color(0.16f, 1f, 0.58f);
        Color eye = new Color(1f, 0.15f, 0.08f);

        AddPixel("ParasiteShadow", new Vector3(0f, 0.06f, 0f), new Vector3(1.35f, 0.035f, 1.35f), new Color(0f, 0f, 0f, 0.38f), Color.black, true);
        AddPixel("ParasiteHead", Vector3.up * 0.16f, new Vector3(0.78f, 0.10f, 0.78f), body, glow * 1.6f, false);
        AddPixel("ParasiteFace", new Vector3(0f, 0.22f, 0.24f), new Vector3(0.58f, 0.07f, 0.22f), new Color(0.03f, 0.38f, 0.24f), glow * 1.2f, false);

        AddPixel("ParasiteEye_L", new Vector3(-0.18f, 0.28f, 0.38f), new Vector3(0.14f, 0.08f, 0.08f), eye, eye * 5f, false);
        AddPixel("ParasiteEye_R", new Vector3(0.18f, 0.28f, 0.38f), new Vector3(0.14f, 0.08f, 0.08f), eye, eye * 5f, false);
        AddPixel("ParasiteMouth", new Vector3(0f, 0.29f, 0.41f), new Vector3(0.12f, 0.06f, 0.06f), dark, glow * 0.8f, false);

        float[,] tentacles =
        {
            {-0.48f, 0.13f,  0.34f, 0.22f, 0.08f, 0.48f, -25f},
            { 0.48f, 0.13f,  0.34f, 0.22f, 0.08f, 0.48f,  25f},
            {-0.58f, 0.12f,  0.02f, 0.20f, 0.08f, 0.58f,  65f},
            { 0.58f, 0.12f,  0.02f, 0.20f, 0.08f, 0.58f, -65f},
            {-0.42f, 0.12f, -0.38f, 0.20f, 0.08f, 0.58f,  28f},
            { 0.42f, 0.12f, -0.38f, 0.20f, 0.08f, 0.58f, -28f},
            {-0.16f, 0.11f, -0.58f, 0.18f, 0.08f, 0.52f,   6f},
            { 0.16f, 0.11f, -0.58f, 0.18f, 0.08f, 0.52f,  -6f}
        };

        for (int i = 0; i < tentacles.GetLength(0); i++)
        {
            var t = AddPixel(
                "ParasiteTentacle_" + i,
                new Vector3(tentacles[i, 0], tentacles[i, 1], tentacles[i, 2]),
                new Vector3(tentacles[i, 3], tentacles[i, 4], tentacles[i, 5]),
                i % 2 == 0 ? body * 0.82f : body * 0.68f,
                glow * 0.7f,
                false);
            t.transform.localRotation = Quaternion.Euler(0f, tentacles[i, 6], 0f);
        }

        AddPixel("ParasiteHighlight", new Vector3(-0.17f, 0.31f, -0.08f), new Vector3(0.18f, 0.045f, 0.18f), new Color(0.35f, 1f, 0.62f), glow * 3f, false);
        AddPixel("ParasiteHighlight_2", new Vector3(0.20f, 0.30f, -0.12f), new Vector3(0.12f, 0.045f, 0.12f), new Color(0.25f, 0.9f, 0.52f), glow * 2.5f, false);
    }

    // ---- GUARD ----
    private void BuildGuard()
    {
        var torso = AddPart(PrimitiveType.Cube, Vector3.up * 0.75f, new Vector3(0.52f, 0.6f, 0.32f));
        ApplyLitMat(torso, new Color(0.18f, 0.18f, 0.22f), new Color(0.8f, 0.1f, 0.05f) * 0.4f, 0.7f, 0.45f);

        var head = AddPart(PrimitiveType.Cube, Vector3.up * 1.3f, new Vector3(0.38f, 0.38f, 0.38f));
        ApplyLitMat(head, new Color(0.14f, 0.14f, 0.18f), new Color(0.8f, 0.15f, 0.05f) * 0.6f, 0.6f, 0.5f);

        var visor = AddPart(PrimitiveType.Cube, new Vector3(0f, 1.32f, 0.2f), new Vector3(0.28f, 0.1f, 0.06f));
        ApplyLitMat(visor, new Color(1f, 0.2f, 0.05f), new Color(1f, 0.2f, 0.05f) * 3f, 0.2f, 0.95f);

        AddLimb(new Vector3( 0.36f, 0.78f, 0f), new Vector3(0.18f, 0.5f, 0.18f), 25f,  new Color(0.18f, 0.18f, 0.22f));
        AddLimb(new Vector3(-0.36f, 0.78f, 0f), new Vector3(0.18f, 0.5f, 0.18f), -25f, new Color(0.18f, 0.18f, 0.22f));
        AddLimb(new Vector3( 0.18f, 0.2f, 0f),  new Vector3(0.2f,  0.52f, 0.2f),  8f,  new Color(0.16f, 0.16f, 0.2f));
        AddLimb(new Vector3(-0.18f, 0.2f, 0f),  new Vector3(0.2f,  0.52f, 0.2f), -8f,  new Color(0.16f, 0.16f, 0.2f));

        var shoulder = AddPart(PrimitiveType.Cube, new Vector3(0.42f, 1.05f, 0f), new Vector3(0.22f, 0.22f, 0.32f));
        ApplyLitMat(shoulder, new Color(0.8f, 0.1f, 0.05f), new Color(0.8f, 0.1f, 0.05f) * 1.2f, 0.5f, 0.6f);
        var shoulderL = AddPart(PrimitiveType.Cube, new Vector3(-0.42f, 1.05f, 0f), new Vector3(0.22f, 0.22f, 0.32f));
        ApplyLitMat(shoulderL, new Color(0.8f, 0.1f, 0.05f), new Color(0.8f, 0.1f, 0.05f) * 1.2f, 0.5f, 0.6f);
    }

    // ---- SCIENTIST ----
    private void BuildScientist()
    {
        var coat = AddPart(PrimitiveType.Cube, Vector3.up * 0.72f, new Vector3(0.44f, 0.65f, 0.28f));
        ApplyLitMat(coat, new Color(0.88f, 0.9f, 0.94f), Color.black, 0.1f, 0.3f);

        var lapelL = AddPart(PrimitiveType.Cube, new Vector3( 0.1f, 0.82f, 0.15f), new Vector3(0.1f, 0.26f, 0.04f));
        ApplyLitMat(lapelL, new Color(0.12f, 0.42f, 0.85f), new Color(0.12f, 0.42f, 0.85f) * 0.5f, 0.1f, 0.4f);
        var lapelR = AddPart(PrimitiveType.Cube, new Vector3(-0.1f, 0.82f, 0.15f), new Vector3(0.1f, 0.26f, 0.04f));
        ApplyLitMat(lapelR, new Color(0.12f, 0.42f, 0.85f), new Color(0.12f, 0.42f, 0.85f) * 0.5f, 0.1f, 0.4f);

        var head = AddPart(PrimitiveType.Sphere, Vector3.up * 1.28f, Vector3.one * 0.35f);
        ApplyLitMat(head, new Color(0.85f, 0.72f, 0.6f), Color.black, 0.05f, 0.25f);

        var glasses = AddPart(PrimitiveType.Cube, new Vector3(0f, 1.3f, 0.18f), new Vector3(0.3f, 0.1f, 0.04f));
        ApplyLitMat(glasses, new Color(0.15f, 0.55f, 1f), new Color(0.15f, 0.55f, 1f) * 2.5f, 0.4f, 0.95f);

        var clip = AddPart(PrimitiveType.Cube, new Vector3(0.16f, 0.72f, 0.16f), new Vector3(0.04f, 0.18f, 0.04f));
        ApplyLitMat(clip, new Color(0.9f, 0.85f, 0.2f), new Color(0.9f, 0.85f, 0.2f) * 1.5f, 0.3f, 0.7f);

        AddLimb(new Vector3( 0.3f, 0.75f, 0f), new Vector3(0.14f, 0.55f, 0.14f), 18f,  new Color(0.88f, 0.9f, 0.94f));
        AddLimb(new Vector3(-0.3f, 0.75f, 0f), new Vector3(0.14f, 0.55f, 0.14f), -18f, new Color(0.88f, 0.9f, 0.94f));
        AddLimb(new Vector3( 0.14f, 0.18f, 0f), new Vector3(0.16f, 0.5f, 0.16f), 6f,   new Color(0.22f, 0.22f, 0.28f));
        AddLimb(new Vector3(-0.14f, 0.18f, 0f), new Vector3(0.16f, 0.5f, 0.16f), -6f,  new Color(0.22f, 0.22f, 0.28f));
    }

    // ---- GENERIC ----
    private void BuildGeneric()
    {
        var torso = AddPart(PrimitiveType.Cube, Vector3.up * 0.72f, new Vector3(0.45f, 0.6f, 0.28f));
        ApplyLitMat(torso, new Color(0.4f, 0.4f, 0.44f), Color.black, 0.3f, 0.35f);
        var head = AddPart(PrimitiveType.Sphere, Vector3.up * 1.26f, Vector3.one * 0.34f);
        ApplyLitMat(head, new Color(0.5f, 0.45f, 0.4f), Color.black, 0.05f, 0.2f);
        AddLimb(new Vector3( 0.3f,  0.72f, 0f), new Vector3(0.16f, 0.52f, 0.16f), 15f,  new Color(0.4f, 0.4f, 0.44f));
        AddLimb(new Vector3(-0.3f,  0.72f, 0f), new Vector3(0.16f, 0.52f, 0.16f), -15f, new Color(0.4f, 0.4f, 0.44f));
        AddLimb(new Vector3( 0.15f, 0.18f, 0f), new Vector3(0.18f, 0.5f, 0.18f), 7f,   new Color(0.35f, 0.35f, 0.38f));
        AddLimb(new Vector3(-0.15f, 0.18f, 0f), new Vector3(0.18f, 0.5f, 0.18f), -7f,  new Color(0.35f, 0.35f, 0.38f));
    }

    // ---- HELPERS ----
    private GameObject AddPixel(string name, Vector3 localPos, Vector3 localScale, Color baseColor, Color emission, bool transparent)
    {
        var go = AddPart(PrimitiveType.Cube, localPos, localScale);
        go.name = name;
        if (transparent)
            ApplyTransparentMat(go, baseColor, emission);
        else
            ApplyLitMat(go, baseColor, emission, 0.15f, 0.35f);
        return go;
    }

    private GameObject AddPart(PrimitiveType type, Vector3 localPos, Vector3 localScale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    private void AddLimb(Vector3 pos, Vector3 scale, float tiltZ, Color color)
    {
        var go = AddPart(PrimitiveType.Capsule, pos, scale);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
        ApplyLitMat(go, color, Color.black, 0.3f, 0.3f);
    }

    private void ApplyLitMat(GameObject go, Color baseColor, Color emission, float metallic, float smoothness)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit) { name = "M_" + go.name + "_Runtime" };
        if (mat.HasProperty(PropBaseColor))  mat.SetColor(PropBaseColor, baseColor);
        if (mat.HasProperty(PropMetallic))   mat.SetFloat(PropMetallic, metallic);
        if (mat.HasProperty(PropSmooth))     mat.SetFloat(PropSmooth, smoothness);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty(PropEmission))   mat.SetColor(PropEmission, emission);
        go.GetComponent<Renderer>().material = mat;
    }

    private void ApplyTransparentMat(GameObject go, Color baseColor, Color emission)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit) { name = "M_Transparent_Runtime" };
        if (mat.HasProperty(PropBaseColor)) mat.SetColor(PropBaseColor, baseColor);
        if (mat.HasProperty(PropSurface))   mat.SetFloat(PropSurface, 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty(PropEmission)) mat.SetColor(PropEmission, emission);
        mat.renderQueue = 3000;
        go.GetComponent<Renderer>().material = mat;
    }
}
