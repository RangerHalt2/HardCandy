using UnityEngine;

public class Inmate : MonoBehaviour
{
    [Header("Wake Up")]
    [SerializeField] private float earliestWakeHour = 6f;
    [SerializeField] private float latestWakeHour = 6.5f;

    public Cell AssignedCell { get; private set; }
    public float WakeHour { get; private set; }

    private void Awake() => RollWakeHour();

    private void Start()
    {
        if (DayManager.Instance != null) DayManager.Instance.OnNewDay += HandleNewDay;
    }

    private void OnDestroy()
    {
        if (DayManager.Instance != null) DayManager.Instance.OnNewDay -= HandleNewDay;
        ReleaseCell();
    }

    public void RollWakeHour()
    {
        WakeHour = Random.Range(earliestWakeHour, latestWakeHour);
    }

    public bool AssignCell(Cell cell)
    {
        if (cell == null) return false;
        if (cell == AssignedCell) return true;
        if (!cell.TryAdd(this)) return false;

        ReleaseCell();
        AssignedCell = cell;
        return true;
    }

    public void ReleaseCell()
    {
        if (AssignedCell == null) return;
        AssignedCell.Remove(this);
        AssignedCell = null;
    }

    public bool IsAllowedIn(Zone zone)
    {
        if (zone == null) return true;
        if (zone.Type == ZoneType.Cell) return AssignedCell != null && AssignedCell.Zone == zone;
        return zone.Access != ZoneAccess.Prohibited;
    }

    public bool IsAllowedAt(Vector3 point) => IsAllowedIn(ZoneRegistry.GetZoneAt(point));

    private void HandleNewDay(int day) => RollWakeHour();
}
