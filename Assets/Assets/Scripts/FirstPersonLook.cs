using UnityEngine;
using UnityEngine.InputSystem;

public class FirstPersonLook : MonoBehaviour
{
    [SerializeField] private float sensitivity = 0.18f;
    [SerializeField] private float pitchMin = -88f;
    [SerializeField] private float pitchMax = 88f;

    private float _yaw;
    private float _pitch;

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        var fwd = transform.eulerAngles;
        _yaw = fwd.y;
        _pitch = fwd.x;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LateUpdate()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Keyboard.current?.leftAltKey.isPressed == true && Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 delta = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
        _yaw += delta.x * sensitivity;
        _pitch -= delta.y * sensitivity;
        _pitch = Mathf.Clamp(_pitch, pitchMin, pitchMax);
        transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
    }
}
