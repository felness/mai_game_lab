using UnityEngine;

public class CameraRig : MonoBehaviour
{
    [SerializeField] private float height = 22f;
    [SerializeField] private float followSpeed = 6f;
    [SerializeField] private float tiltAngle = 70f;

    private Transform _lastTarget;

    private void LateUpdate()
    {
        if (GameplayModeController.Instance?.IsFirstPerson == true) return;

        Transform target = GetTarget();
        if (target == null) return;

        // Snap immediately when the followed entity switches (possession / exit)
        if (_lastTarget != target)
        {
            transform.position = target.position + Vector3.up * height - Vector3.forward * (height * 0.2f);
            _lastTarget = target;
        }

        Vector3 desiredPos = target.position + Vector3.up * height - Vector3.forward * (height * 0.2f);
        transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(tiltAngle, 0f, 0f);
    }

    private Transform GetTarget()
    {
        var p = ParasiteController.Instance;
        if (p == null) return null;
        return p.HasPossessedBody ? p.PossessedBodyTransform : p.transform;
    }
}
