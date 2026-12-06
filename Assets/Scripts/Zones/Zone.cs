using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
public class Zone : MonoBehaviour
{
    [SerializeField] private ZoneType type = ZoneType.Commons;
    [SerializeField] private ZoneAccess access = ZoneAccess.Unrestricted;

    [Header("Random Points")]
    [SerializeField] private float navMeshSampleRadius = 1.5f;
    [SerializeField] private int randomPointAttempts = 15;

    private BoxCollider area;

    public ZoneType Type => type;
    public ZoneAccess Access => access;
    public BoxCollider Area => area != null ? area : area = GetComponent<BoxCollider>();

    public float Volume
    {
        get
        {
            Vector3 size = Vector3.Scale(Area.size, transform.lossyScale);
            return Mathf.Abs(size.x * size.y * size.z);
        }
    }

    private void Awake()
    {
        Area.isTrigger = true;
    }

    public void SetDefinition(ZoneType newType, ZoneAccess newAccess)
    {
        type = newType;
        access = newAccess;
    }

    private void OnEnable() => ZoneRegistry.Register(this);
    private void OnDisable() => ZoneRegistry.Unregister(this);

    public bool Contains(Vector3 worldPoint)
    {
        Vector3 local = ToLocalOffset(worldPoint);
        Vector3 half = Area.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    public bool ContainsFootprint(Vector3 worldPoint)
    {
        Vector3 local = ToLocalOffset(worldPoint);
        Vector3 half = Area.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z;
    }

    public bool TryGetRandomPoint(out Vector3 point)
    {
        Vector3 half = Area.size * 0.5f;
        float floorY = Area.center.y - half.y;

        for (int i = 0; i < randomPointAttempts; i++)
        {
            Vector3 local = new Vector3(
                Area.center.x + Random.Range(-half.x, half.x),
                floorY,
                Area.center.z + Random.Range(-half.z, half.z));

            Vector3 candidate = Area.transform.TransformPoint(local);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas)
                && ContainsFootprint(hit.position))
            {
                point = hit.position;
                return true;
            }
        }

        point = transform.position;
        return false;
    }

    private Vector3 ToLocalOffset(Vector3 worldPoint)
    {
        return Area.transform.InverseTransformPoint(worldPoint) - Area.center;
    }

    private void OnDrawGizmos()
    {
        Color color = access switch
        {
            ZoneAccess.Restricted => new Color(1f, 0.8f, 0f),
            ZoneAccess.Prohibited => new Color(1f, 0.15f, 0.15f),
            _ => new Color(0.2f, 0.9f, 0.3f)
        };

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(color.r, color.g, color.b, 0.12f);
        Gizmos.DrawCube(Area.center, Area.size);
        Gizmos.color = color;
        Gizmos.DrawWireCube(Area.center, Area.size);
    }
}
