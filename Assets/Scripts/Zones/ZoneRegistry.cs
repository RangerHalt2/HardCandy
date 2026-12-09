using System.Collections.Generic;
using UnityEngine;

public static class ZoneRegistry
{
    private static readonly List<Zone> zones = new List<Zone>();

    public static IReadOnlyList<Zone> All => zones;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => zones.Clear();

    public static void Register(Zone zone)
    {
        if (zone != null && !zones.Contains(zone)) zones.Add(zone);
    }

    public static void Unregister(Zone zone) => zones.Remove(zone);

    public static Zone GetZoneAt(Vector3 point)
    {
        Zone best = null;
        foreach (Zone zone in zones)
        {
            if (!zone.Contains(point)) continue;
            if (best == null || Outranks(zone, best)) best = zone;
        }
        return best;
    }

    public static ZoneAccess GetAccessAt(Vector3 point)
    {
        Zone zone = GetZoneAt(point);
        return zone != null ? zone.Access : ZoneAccess.Unrestricted;
    }

    public static List<Zone> GetZones(ZoneType type, ZoneAccess maxAccess = ZoneAccess.Prohibited)
    {
        List<Zone> result = new List<Zone>();
        foreach (Zone zone in zones)
        {
            if (zone.Type == type && zone.Access <= maxAccess) result.Add(zone);
        }
        return result;
    }

    public static bool TryGetRandomPoint(ZoneType type, ZoneAccess maxAccess, out Vector3 point, out Zone zone)
    {
        List<Zone> candidates = GetZones(type, maxAccess);
        Shuffle(candidates);

        foreach (Zone candidate in candidates)
        {
            if (candidate.TryGetRandomPoint(out point) && GetAccessAt(point) <= maxAccess)
            {
                zone = candidate;
                return true;
            }
        }

        point = Vector3.zero;
        zone = null;
        return false;
    }

    private static bool Outranks(Zone candidate, Zone current)
    {
        if (candidate.Access != current.Access) return candidate.Access > current.Access;
        return candidate.Volume < current.Volume;
    }

    private static void Shuffle(List<Zone> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
