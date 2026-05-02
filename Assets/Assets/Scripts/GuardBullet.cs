using UnityEngine;

public class GuardBullet : MonoBehaviour
{
    private float      _damage;
    private float      _maxRange;
    private float      _traveled;
    private GameObject _source;

    private const float Speed = 26f;

    public void Init(float damage, float range, GameObject source)
    {
        _damage   = damage;
        _maxRange = range;
        _source   = source;
        BuildVisual();
    }

    private void BuildVisual()
    {
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.SetParent(transform, false);
        sphere.transform.localScale = Vector3.one * 0.11f;
        Object.Destroy(sphere.GetComponent<Collider>());

        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(lit);
        if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor",    new Color(1f, 0.7f, 0.15f));
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.1f) * 16f);
        sphere.GetComponent<Renderer>().material = mat;

        var lg = new GameObject("BulletLight");
        lg.transform.SetParent(transform, false);
        var l = lg.AddComponent<Light>();
        l.type      = LightType.Point;
        l.color     = new Color(1f, 0.55f, 0.1f);
        l.intensity = 2f;
        l.range     = 2.5f;
    }

    private void Update()
    {
        float step = Speed * Time.deltaTime;
        Vector3 dir = transform.forward;

        if (Physics.Raycast(transform.position, dir, out RaycastHit hit, step + 0.18f))
        {
            if (hit.collider.gameObject != _source && !hit.collider.isTrigger)
            {
                var npc = hit.collider.GetComponent<NPCBody>();
                if (npc != null && !npc.IsPossessed) { npc.TakeDamage(_damage); SpawnImpact(hit.point); return; }

                var parasite = hit.collider.GetComponent<ParasiteController>();
                if (parasite != null) { parasite.TakeDamage(_damage); SpawnImpact(hit.point); return; }

                SpawnImpact(hit.point);  // hit wall / furniture
                return;
            }
        }

        transform.position += dir * step;
        _traveled += step;
        if (_traveled >= _maxRange) Destroy(gameObject);
    }

    private void SpawnImpact(Vector3 pos)
    {
        var go = new GameObject("BulletImpact");
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.5f, 0.1f);
        l.intensity = 4f;
        l.range = 3f;
        Object.Destroy(go, 0.07f);
        Destroy(gameObject);
    }
}
