using UnityEngine;

public class AggressionSystem : MonoBehaviour
{
    private static AggressionSystem s_instance;
    public static AggressionSystem Instance
    {
        get
        {
            if (s_instance == null)
            {
                s_instance = Object.FindFirstObjectByType<AggressionSystem>();
                if (s_instance == null)
                    s_instance = new GameObject("[AggressionSystem]").AddComponent<AggressionSystem>();
            }
            return s_instance;
        }
    }

    [SerializeField] private float globalAlertDecayRate = 0.04f;

    public float GlobalAlert { get; private set; }
    public Transform AggroTarget { get; private set; }

    private int _directorIndex;
    private static readonly float[]  DirectorThresholds = { 0.45f, 0.72f, 0.92f };
    private static readonly string[] DirectorLines =
    {
        "Дежурный персонал: в комплексе зафиксирована аномалия. Всем проверить посты.",
        "Образец активен. Полная боевая готовность. Стрелять на поражение.",
        "Образец движется к EVAC-7. Это ловушка. Команда ликвидации — на позиции."
    };

    private void Awake()
    {
        if (s_instance != null && s_instance != this) { Destroy(gameObject); return; }
        s_instance = this;
    }

    private void Update()
    {
        GlobalAlert = Mathf.Max(0f, GlobalAlert - globalAlertDecayRate * Time.deltaTime);

        // Director broadcasts at escalation thresholds
        if (_directorIndex < DirectorThresholds.Length && GlobalAlert >= DirectorThresholds[_directorIndex])
        {
            GameUI.Instance?.ShowNarrativeBanner("ДИРЕКТОР", DirectorLines[_directorIndex]);
            _directorIndex++;
        }

        // update aggro target to current possessed body or parasite
        if (ParasiteController.Instance != null)
        {
            var parasite = ParasiteController.Instance;
            AggroTarget = parasite.HasPossessedBody
                ? parasite.PossessedBodyTransform
                : (ParasiteController.Instance.IsVulnerable ? ParasiteController.Instance.transform : null);
        }
    }

    public void NotifyAggression(Vector3 position, float radius, float alertAmount = 0.2f)
    {
        GlobalAlert = Mathf.Min(1f, GlobalAlert + alertAmount);

        var all = Object.FindObjectsByType<NPC_AI>(FindObjectsSortMode.None);
        foreach (var ai in all)
        {
            float dist = Vector3.Distance(position, ai.transform.position);
            if (dist <= radius)
                ai.SetAggro(AggroTarget);
        }
    }

    public void NotifyZoneViolation(Vector3 position)
    {
        GlobalAlert = Mathf.Min(1f, GlobalAlert + 0.45f);
        NotifyAggression(position, 18f, 0f);
    }

    public void NotifyCameraSight(Vector3 position, float radius, float alertAmount = 0.08f)
    {
        GlobalAlert = Mathf.Min(1f, GlobalAlert + alertAmount);

        var all = Object.FindObjectsByType<NPC_AI>(FindObjectsSortMode.None);
        foreach (var ai in all)
        {
            float dist = Vector3.Distance(position, ai.transform.position);
            if (dist <= radius)
                ai.InvestigatePosition(position);
        }
    }

    public void NotifyBodyDestroyed(Vector3 position)
    {
        GlobalAlert = Mathf.Min(1f, GlobalAlert + 0.25f);
        NotifyAggression(position, 12f, 0f);
    }

    public void OnTerminalHacked(Vector3 position)
    {
        GlobalAlert = Mathf.Max(0f, GlobalAlert - 0.35f);
        // Reset director index so broadcasts can fire again if alert rises
        _directorIndex = 0;
    }

    public void OnPossessionEvent(Vector3 position)
    {
        GlobalAlert = Mathf.Min(1f, GlobalAlert + 0.05f);
        // The body-switch makes a faint noise — nearby guards get suspicious
        var all = Object.FindObjectsByType<NPC_AI>(FindObjectsSortMode.None);
        foreach (var ai in all)
        {
            if (Vector3.Distance(position, ai.transform.position) < 8f)
                ai.HearNoise(position, 0.4f);
        }
    }

    private void OnDestroy() { if (s_instance == this) s_instance = null; }
}
