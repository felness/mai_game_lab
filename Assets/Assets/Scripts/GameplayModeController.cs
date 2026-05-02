using UnityEngine;
using UnityEngine.InputSystem;

public class GameplayModeController : MonoBehaviour
{
    public static GameplayModeController Instance { get; private set; }

    private Camera topDownCamera;
    private Camera firstPersonCamera;

    public bool IsFirstPerson { get; private set; }

    private FirstPersonLook _fpsLook;
    private AudioListener _tdListener;
    private AudioListener _fpListener;

    private void Awake()
    {
        if (Instance != null && Instance != this) { enabled = false; return; }
        Instance = this;
    }

    private bool _ready;

    public void Init(Camera topDown, Camera firstPerson)
    {
        topDownCamera    = topDown;
        firstPersonCamera = firstPerson;
        _fpsLook    = firstPersonCamera?.GetComponent<FirstPersonLook>();
        _tdListener = topDownCamera?.GetComponent<AudioListener>();
        _fpListener = firstPersonCamera?.GetComponent<AudioListener>();
        _ready = true;
        SetTopDown();
    }

    private void Start()
    {
        // cameras are wired via Init(); nothing to do here
    }

    private void Update()
    {
        if (!_ready) return;
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;
        if (Keyboard.current?.vKey.wasPressedThisFrame == true)
        {
            if (IsFirstPerson) SetTopDown();
            else SetFirstPerson();
        }
    }

    private void LateUpdate()
    {
        if (!_ready || !IsFirstPerson || firstPersonCamera == null) return;

        Transform follow = GetActiveEntityTransform();
        if (follow == null) return;
        firstPersonCamera.transform.position = follow.position + Vector3.up * 0.9f;
    }

    private Transform GetActiveEntityTransform()
    {
        if (ParasiteController.Instance == null) return null;
        if (ParasiteController.Instance.HasPossessedBody)
            return ParasiteController.Instance.PossessedBodyTransform;
        return ParasiteController.Instance.transform;
    }

    public void SetTopDown()
    {
        IsFirstPerson = false;
        if (topDownCamera) { topDownCamera.gameObject.SetActive(true); topDownCamera.tag = "MainCamera"; }
        if (firstPersonCamera) { firstPersonCamera.gameObject.SetActive(false); }
        if (_fpsLook) _fpsLook.enabled = false;
        if (_tdListener) _tdListener.enabled = true;
        if (_fpListener) _fpListener.enabled = false;
    }

    public void SetFirstPerson()
    {
        IsFirstPerson = true;
        if (topDownCamera) { topDownCamera.gameObject.SetActive(false); }
        if (firstPersonCamera) { firstPersonCamera.gameObject.SetActive(true); firstPersonCamera.tag = "MainCamera"; }
        if (_fpsLook) _fpsLook.enabled = true;
        if (_tdListener) _tdListener.enabled = false;
        if (_fpListener) _fpListener.enabled = true;
    }
}
