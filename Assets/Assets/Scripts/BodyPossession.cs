using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ParasiteController))]
public class BodyPossession : MonoBehaviour
{
    [SerializeField] private float possessRange = 6f;
    [SerializeField] private float transferRange = 8f;

    private ParasiteController _parasite;
    private float _lastPressTime;
    private float _scanTimer;

    private void Awake() => _parasite = GetComponent<ParasiteController>();

    // Cached for GameUI.
    public NPCBody NearestTransferTarget { get; private set; }

    private void Update()
    {
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;

        _scanTimer -= Time.deltaTime;
        if (_scanTimer <= 0f)
        {
            _scanTimer = 0.1f;
            RefreshTransferTarget();
        }

        if (Keyboard.current?.tabKey.wasPressedThisFrame == true && _parasite.IsPossessing)
        {
            ExitCurrentBody();
            return;
        }

        if (Keyboard.current?.eKey.wasPressedThisFrame != true) return;
        if (Time.time - _lastPressTime < 0.3f) return;
        _lastPressTime = Time.time;

        if (_parasite.IsPossessing)
        {
            RefreshTransferTarget();
            if (NearestTransferTarget != null)
                DirectTransfer(NearestTransferTarget);
            else
                GameUI.Instance?.ShowZoneWarning($"Нет тела для перехода в радиусе {transferRange:F0}u. Tab — выйти из тела");
        }
        else
        {
            TryPossessNearest();
        }
    }

    private void RefreshTransferTarget()
    {
        if (!_parasite.IsPossessing)
        {
            NearestTransferTarget = null;
            return;
        }

        Vector3 fromPos = _parasite.PossessedBody != null
            ? _parasite.PossessedBody.transform.position
            : transform.position;
        NearestTransferTarget = FindNearestFreeBody(fromPos, transferRange);
    }

    private void DirectTransfer(NPCBody newBody)
    {
        var oldBody = _parasite.PossessedBody;
        if (oldBody == null || newBody == null) return;
        if (newBody == oldBody || newBody.IsPossessed || newBody.CurrentHealth <= 0f) return;

        if (!_parasite.TransferPossession(newBody))
        {
            GameUI.Instance?.ShowZoneWarning("Переход сорвался: тело недоступно");
            return;
        }
        NearestTransferTarget = null;

        GameStateManager.Instance?.RegisterBodyUsed();
        AggressionSystem.Instance?.OnPossessionEvent(newBody.transform.position);
        ProceduralSFX.Play(ProceduralSFX.SoundType.PossessionIn);
        ScreenEffects.Flash(new Color(0.55f, 1f, 0.25f), 0.4f, 4f);
    }

    private void TryPossessNearest()
    {
        NPCBody best = FindNearestFreeBody(transform.position, possessRange);
        if (best == null)
        {
            GameUI.Instance?.ShowZoneWarning($"Нет живого тела в радиусе {possessRange:F0}u");
            return;
        }

        _parasite.BeginPossession(best);
        best.OnPossessed();
        NearestTransferTarget = null;

        GameStateManager.Instance?.RegisterBodyUsed();
        AggressionSystem.Instance?.OnPossessionEvent(best.transform.position);
        ProceduralSFX.Play(ProceduralSFX.SoundType.PossessionIn);
        ScreenEffects.Flash(new Color(0.3f, 1f, 0.6f), 0.45f, 3.5f);
    }

    private void ExitCurrentBody()
    {
        var body = _parasite.PossessedBody;
        if (body == null)
        {
            _parasite.ExitPossession(transform.position);
            NearestTransferTarget = null;
            return;
        }

        Vector3 exitPos = body.transform.position;
        body.OnReleased();
        _parasite.ExitPossession(exitPos);
        NearestTransferTarget = null;

        ProceduralSFX.Play(ProceduralSFX.SoundType.PossessionOut);
        ScreenEffects.Flash(new Color(1f, 1f, 1f), 0.35f, 6f);
    }

    private NPCBody FindNearestFreeBody(Vector3 fromPos, float range)
    {
        NPCBody best = null;
        float bestDist = range;
        foreach (var body in Object.FindObjectsByType<NPCBody>(FindObjectsSortMode.None))
        {
            if (body == null || body.IsPossessed) continue;
            if (body.CurrentHealth <= 0f) continue;
            float d = FlatDistance(fromPos, body.transform.position);
            if (d < bestDist) { bestDist = d; best = body; }
        }
        return best;
    }

    private float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.8f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, possessRange);
    }
}
