using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Zone))]
public class Cell : MonoBehaviour
{
    [SerializeField] private int capacity = 2;
    [SerializeField] private Transform[] occupantSpots;

    private readonly List<Inmate> occupants = new List<Inmate>();
    private Zone zone;

    public Zone Zone => zone != null ? zone : zone = GetComponent<Zone>();
    public int Capacity => capacity;
    public IReadOnlyList<Inmate> Occupants => occupants;
    public int FreeSpace => Mathf.Max(0, capacity - occupants.Count);
    public bool HasRoom => FreeSpace > 0;

    private void Reset() => ApplyCellDefinition();

    private void Awake() => ApplyCellDefinition();

    private void OnEnable() => CellRegistry.Register(this);
    private void OnDisable() => CellRegistry.Unregister(this);

    public bool IsOccupant(Inmate inmate) => occupants.Contains(inmate);

    public bool TryAdd(Inmate inmate)
    {
        if (inmate == null) return false;
        if (occupants.Contains(inmate)) return true;
        if (!HasRoom) return false;

        occupants.Add(inmate);
        return true;
    }

    public void Remove(Inmate inmate) => occupants.Remove(inmate);

    public Vector3 GetSpotFor(Inmate inmate)
    {
        int index = occupants.IndexOf(inmate);
        if (index >= 0 && occupantSpots != null && index < occupantSpots.Length && occupantSpots[index] != null)
            return occupantSpots[index].position;

        return Zone.TryGetRandomPoint(out Vector3 point) ? point : transform.position;
    }

    private void ApplyCellDefinition()
    {
        Zone.SetDefinition(ZoneType.Cell, ZoneAccess.Prohibited);
    }

    private void OnDrawGizmosSelected()
    {
        if (occupantSpots == null) return;

        Gizmos.color = Color.cyan;
        foreach (Transform spot in occupantSpots)
        {
            if (spot != null) Gizmos.DrawWireSphere(spot.position, 0.3f);
        }
    }
}
