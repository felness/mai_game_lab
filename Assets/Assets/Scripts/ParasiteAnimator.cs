using UnityEngine;

// Attached at runtime by HostVisualDetail — animates the parasite's idle state.
public class ParasiteAnimator : MonoBehaviour
{
    private float _t;
    private Vector3 _baseLocalPos;
    private Renderer[] _glowNodes;   // bioluminescent nodes cached by emission color

    private void Start()
    {
        _baseLocalPos = transform.localPosition;

        // Cache all child renderers that have strong green emission (bio-nodes + organs)
        var all = GetComponentsInChildren<Renderer>();
        var nodes = new System.Collections.Generic.List<Renderer>();
        foreach (var r in all)
        {
            if (r.material.HasProperty("_EmissionColor"))
            {
                Color e = r.material.GetColor("_EmissionColor");
                if (e.g > e.r * 1.5f && e.g > 0.5f)
                    nodes.Add(r);
            }
        }
        _glowNodes = nodes.ToArray();
    }

    private void Update()
    {
        _t += Time.deltaTime;

        // Gentle floating: Y bob
        float bob = Mathf.Sin(_t * 1.4f) * 0.055f;
        transform.localPosition = _baseLocalPos + new Vector3(
            Mathf.Sin(_t * 0.7f) * 0.018f,
            bob,
            Mathf.Sin(_t * 0.5f) * 0.012f);

        // Slow body rotation sway
        transform.localRotation = Quaternion.Euler(
            Mathf.Sin(_t * 0.6f) * 3.5f,
            Mathf.Sin(_t * 0.35f) * 5f,
            Mathf.Sin(_t * 0.8f) * 2.5f);

        // Bioluminescent pulse on nodes/organs
        float pulse = (Mathf.Sin(_t * 2.2f) + 1f) * 0.5f;
        float pulse2 = (Mathf.Sin(_t * 3.5f + 1.2f) + 1f) * 0.5f;
        for (int i = 0; i < _glowNodes.Length; i++)
        {
            var mat = _glowNodes[i].material;
            if (!mat.HasProperty("_EmissionColor")) continue;
            float p = (i % 2 == 0) ? pulse : pulse2;
            Color baseEmit = new Color(0.1f, 0.95f, 0.45f);
            mat.SetColor("_EmissionColor", baseEmit * (1.2f + p * 2.2f));
        }
    }
}
