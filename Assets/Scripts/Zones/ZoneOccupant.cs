using System;
using UnityEngine;

public class ZoneOccupant : MonoBehaviour
{
    [SerializeField] private float checkInterval = 0.25f;
    [SerializeField] private bool logChanges;

    private float nextCheck;

    public Zone CurrentZone { get; private set; }
    public ZoneAccess CurrentAccess => CurrentZone != null ? CurrentZone.Access : ZoneAccess.Unrestricted;

    public event Action<Zone, Zone> ZoneChanged;

    private void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + checkInterval;
        Refresh();
    }

    public void Refresh()
    {
        Zone zone = ZoneRegistry.GetZoneAt(transform.position);
        if (zone == CurrentZone) return;

        Zone previous = CurrentZone;
        CurrentZone = zone;

        if (logChanges)
        {
            string label = zone != null ? $"{zone.Type} ({zone.Access})" : "no zone";
            Debug.Log($"ZONE OCCUPANT - {name} entered {label}");
        }

        ZoneChanged?.Invoke(previous, zone);
    }
}
