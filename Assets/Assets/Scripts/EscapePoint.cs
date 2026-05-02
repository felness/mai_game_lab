using UnityEngine;

public class EscapePoint : MonoBehaviour
{
    private float   _pulseTimer;
    private Vector3 _baseScale;

    private void Awake() => _baseScale = transform.localScale;  // preserves (2.5, 0.1, 2.5) flat disk

    private void Update()
    {
        _pulseTimer += Time.deltaTime;
        float s = 1f + Mathf.Sin(_pulseTimer * 2.5f) * 0.08f;
        transform.localScale = _baseScale * s;  // was Vector3.one*s — turned the disk into a sphere
    }

    private void OnTriggerEnter(Collider other)
    {
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;

        bool isPlayer = other.GetComponent<ParasiteController>() != null
                     || (other.GetComponent<NPCBody>()?.IsPossessed == true);
        if (isPlayer)
            GameStateManager.Instance.TriggerEscape();
    }
}
