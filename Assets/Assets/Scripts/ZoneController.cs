using System.Collections.Generic;
using UnityEngine;

public class ZoneController : MonoBehaviour
{
    public enum ZoneType { Free, GuardOnly, ScientistOnly, Escape }

    [SerializeField] public ZoneType zoneType = ZoneType.Free;
    [SerializeField] public string zoneName = "Zone";

    private ZoneType _lastBannerZone = (ZoneType)(-1);

    // Cooldown per collider: Rigidbody wake-up on possession fires OnTriggerEnter again
    // for bodies already inside the zone. Ignore re-entries within 1.5 seconds.
    private readonly Dictionary<Collider, float> _entryCooldowns = new Dictionary<Collider, float>();

    private void OnTriggerEnter(Collider other)
    {
        if (GameStateManager.Instance?.CurrentState != GameStateManager.State.Playing) return;

        // Suppress duplicate triggers caused by Rigidbody waking on possession
        if (_entryCooldowns.TryGetValue(other, out float last) && Time.time - last < 1.5f) return;
        _entryCooldowns[other] = Time.time;

        bool isPlayer = other.GetComponent<ParasiteController>() != null
                     || other.GetComponent<NPCBody>()?.IsPossessed == true;
        if (isPlayer && _lastBannerZone != zoneType)
        {
            _lastBannerZone = zoneType;
            string lore = NarrativeSystem.Instance?.GetZoneLore(zoneType) ?? "";
            GameUI.Instance?.ShowNarrativeBanner(zoneName.ToUpper(), lore);
        }

        if (zoneType == ZoneType.Free) return;
        if (zoneType == ZoneType.Escape) return;

        // Bare parasite entering a restricted zone
        var parasite = other.GetComponent<ParasiteController>();
        if (parasite != null)
        {
            AggressionSystem.Instance?.NotifyZoneViolation(transform.position);
            GameUI.Instance?.ShowZoneWarning(zoneName + ": несанкционированный доступ!");
            return;
        }

        var body = other.GetComponent<NPCBody>();
        if (body == null || !body.IsPossessed) return;

        bool violation = zoneType == ZoneType.GuardOnly   && body.bodyClass != NPCBody.BodyClass.Guard
                      || zoneType == ZoneType.ScientistOnly && body.bodyClass != NPCBody.BodyClass.Scientist;

        if (violation)
        {
            AggressionSystem.Instance?.NotifyZoneViolation(transform.position);
            string required = zoneType == ZoneType.GuardOnly ? "охранник" : "учёный";
            GameUI.Instance?.ShowZoneWarning($"{zoneName}: требуется {required}!");
        }
    }
}
