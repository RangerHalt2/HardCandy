using System.Collections.Generic;
using UnityEngine;

public class MeetingPoint : MonoBehaviour
{
    [SerializeField] private string displayName;

    private static readonly List<MeetingPoint> all = new List<MeetingPoint>();

    public static IReadOnlyList<MeetingPoint> All => all;

    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Zone Zone => ZoneRegistry.GetZoneAt(transform.position);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => all.Clear();

    private void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
    }

    private void OnDisable() => all.Remove(this);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 0.6f, 1f);
        Gizmos.DrawWireSphere(transform.position, 0.4f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
    }
}
