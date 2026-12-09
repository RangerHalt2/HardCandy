using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PrisonZone : MonoBehaviour
{

    public static PrisonZone CurrentPlayerZone { get; private set; }

    private static readonly List<PrisonZone> playerZones = new List<PrisonZone>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        playerZones.Clear();
        CurrentPlayerZone = null;
    }

    [Header("Zone Configuration")]
    [SerializeField] private string zoneName = "Block A";
    [SerializeField] private SecurityLevel securityLevel;

    [Header("Patrol & Spawn Data")]
    [Tooltip("Spawn locations within the zone")]
    [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

    [Tooltip("Roaming waypoints")]
    [SerializeField] private List<Transform> roamWaypoints = new List<Transform>();

    [Tooltip("Where a player caught by this zone's guards is sent. Put it somewhere safe, e.g. just outside the zone. Leave empty to send them to the nearest Unrestricted zone instead")]
    [SerializeField] private Transform playerReturnPoint;

    public string ZoneName => zoneName;
    public SecurityLevel SecurityLevel => securityLevel;
    public IReadOnlyList<Transform> SpawnPoints => spawnPoints;
    public IReadOnlyList<Transform> RoamWaypoints => roamWaypoints;
    public Transform PlayerReturnPoint => playerReturnPoint;

    public Transform GetSpawnPoint(int index)
    {
        if (spawnPoints != null && spawnPoints.Count > 0)
        {
            return spawnPoints[index % spawnPoints.Count];
        }
        return transform; // default to zone root
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() == null) return;

        playerZones.Remove(this);
        playerZones.Add(this);
        CurrentPlayerZone = this;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerController>() != null) LeaveZone();
    }

    private void OnDisable()
    {
        LeaveZone();
    }

    private void LeaveZone()
    {
        playerZones.Remove(this);
        playerZones.RemoveAll(z => z == null);
        if (CurrentPlayerZone == this || CurrentPlayerZone == null)
            CurrentPlayerZone = playerZones.Count > 0 ? playerZones[playerZones.Count - 1] : null;
    }


    private void OnDrawGizmos()
    {
        // Visual indicator in the Scene view for your whitebox layout
        Gizmos.color = (securityLevel != null) ? securityLevel.DebugZoneColor : Color.gray;
        Gizmos.DrawWireCube(transform.position, Vector3.one * 1.5f);

        if (playerReturnPoint != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(playerReturnPoint.position, 0.5f);
            Gizmos.DrawLine(transform.position, playerReturnPoint.position);
        }

        if (roamWaypoints == null) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < roamWaypoints.Count; i++)
        {
            if (roamWaypoints[i] != null)
            {
                Gizmos.DrawSphere(roamWaypoints[i].position, 0.3f);
                Gizmos.DrawLine(transform.position, roamWaypoints[i].position);
            }
        }
    }
}
