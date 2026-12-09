using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

//Goes on the guard. Fills a 0-100 suspicion meter while the guard can see the player and drains it when it can't.
//Shows a "?" above the guard's head that fills up, then swaps to "!" when full.
//GuardAI on the same object listens to the events itself, so they don't need wiring in the inspector.
public class GuardDetection : MonoBehaviour
{
    [Header("View Cone")]
    [Tooltip("Where the guard sees from. Uses this object + 1.6m up if empty")]
    [SerializeField] private Transform eyes;
    [SerializeField] private float viewAngle = 90f;
    [SerializeField] private float viewDistance = 15f;
    [Tooltip("What blocks the guard's sight (walls, crates, counters...)")]
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Suspicion (0 - 100)")]
    [Tooltip("Suspicion gained per second before any multipliers")]
    [SerializeField] private float baseFillRate = 25f;
    [SerializeField] private float drainRate = 10f;
    [Tooltip("Fill multiplier when the player is right in front of the guard")]
    [SerializeField] private float closeMultiplier = 3f;
    [Tooltip("Fill multiplier when the player is at the edge of the view distance")]
    [SerializeField] private float farMultiplier = 0.3f;
    [SerializeField] private float crouchMultiplier = 0.4f;
    [Tooltip("Set every frame by GuardAI from the security level of the zone the player is in")]
    public float locationModifier = 1f;

    [Header("Icon Above Head")]
    [Tooltip("The world space canvas above the guard's head, turned to face the camera")]
    [SerializeField] private Transform iconRoot;
    [SerializeField] private Image icon;
    [SerializeField] private Sprite questionSprite;
    [SerializeField] private Sprite exclamationSprite;
    [Tooltip("Tint for the \"?\" while suspicion is building")]
    [SerializeField] private Color questionColor = new Color(1f, 0.85f, 0.1f);
    [Tooltip("Tint for the \"!\" once the guard has spotted the player")]
    [SerializeField] private Color exclamationColor = new Color(1f, 0.15f, 0.15f);

    [Header("Events")]
    public UnityEvent<Transform> onSpotted;
    public UnityEvent<Vector3> onHeardNoise;

    public float Suspicion { get; private set; }
    public bool IsAlerted { get; private set; }

    private PlayerController player;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();

        if (icon != null)
        {
            icon.type = Image.Type.Filled;
            icon.fillMethod = Image.FillMethod.Vertical;
        }
        UpdateIcon();
    }

    private void Update()
    {
        if (player == null) return;

        float visible = VisibleFraction(out float distance);
        if (visible > 0f)
        {
            float distanceFactor = Mathf.Lerp(closeMultiplier, farMultiplier, distance / viewDistance);
            float stanceFactor = player.IsCrouching ? crouchMultiplier : 1f;
            Suspicion += baseFillRate * distanceFactor * stanceFactor * locationModifier * visible * Time.deltaTime;
        }
        else
        {
            Suspicion -= drainRate * Time.deltaTime;
        }
        Suspicion = Mathf.Clamp(Suspicion, 0f, 100f);

        if (!IsAlerted && Suspicion >= 100f)
        {
            IsAlerted = true;
            onSpotted.Invoke(player.transform);
        }
        else if (IsAlerted && Suspicion <= 0f)
        {
            IsAlerted = false;
        }

        UpdateIcon();
    }

    private void LateUpdate()
    {
        if (iconRoot != null && Camera.main != null) iconRoot.rotation = Camera.main.transform.rotation;
    }

    public void ClearAlert(float maxSuspicion = 100f)
    {
        IsAlerted = false;
        Suspicion = Mathf.Clamp(Mathf.Min(Suspicion, maxSuspicion), 0f, 100f);
        UpdateIcon();
    }

    //Called by thrown rocks
    public void HearNoise(Vector3 position)
    {
        if (IsAlerted) return;  //already chasing, ignore distractions
        onHeardNoise.Invoke(position);
    }

    //How many of the player's hips/chest/head points the guard can see, from 0 to 1
    private float VisibleFraction(out float distance)
    {
        Vector3 eyePos = eyes != null ? eyes.position : transform.position + Vector3.up * 1.6f;
        Vector3 forward = eyes != null ? eyes.forward : transform.forward;
        distance = Vector3.Distance(eyePos, player.transform.position);

        Vector3[] points = player.GetDetectionPoints();
        int seen = 0;
        foreach (Vector3 point in points)
        {
            Vector3 toPoint = point - eyePos;
            if (toPoint.magnitude > viewDistance) continue;
            if (Vector3.Angle(forward, toPoint) > viewAngle / 2f) continue;

            //Blocked unless the first thing hit is the player
            if (Physics.Linecast(eyePos, point, out RaycastHit hit, obstacleMask, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(player.transform)) continue;

            seen++;
        }
        return (float)seen / points.Length;
    }

    private void UpdateIcon()
    {
        if (icon == null) return;

        icon.enabled = Suspicion > 0f || IsAlerted;
        icon.sprite = IsAlerted ? exclamationSprite : questionSprite;
        icon.color = IsAlerted ? exclamationColor : questionColor;
        icon.fillAmount = IsAlerted ? 1f : Suspicion / 100f;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eyePos = eyes != null ? eyes.position : transform.position + Vector3.up * 1.6f;
        Vector3 forward = eyes != null ? eyes.forward : transform.forward;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(eyePos, Quaternion.Euler(0, -viewAngle / 2f, 0) * forward * viewDistance);
        Gizmos.DrawRay(eyePos, Quaternion.Euler(0, viewAngle / 2f, 0) * forward * viewDistance);
        Gizmos.DrawRay(eyePos, forward * viewDistance);
    }
}
