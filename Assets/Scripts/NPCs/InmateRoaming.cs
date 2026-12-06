using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Inmate))]
[RequireComponent(typeof(NavMeshAgent))]
public class InmateRoaming : MonoBehaviour
{
    public enum Activity
    {
        Idle,
        Traveling,
        Lingering,
        ReturningToCell,
        InCell,
        HeadingToMeetup,
        WaitingAtMeetup
    }

    [Header("Behaviour")]
    [SerializeField] private float thinkInterval = 0.25f;
    [SerializeField] private int destinationAttempts = 6;
    [SerializeField] private float travelTimeoutHours = 1.5f;
    [SerializeField] private float pathCheckSpacing = 0.75f;

    [Header("Talking")]
    [Tooltip("Real seconds the player must be free of menus and dialogue before a held inmate walks off again.")]
    [SerializeField] private float holdReleaseDelay = 0.5f;

    [Header("Animation")]
    [SerializeField] private string walkingParameter = "isWalking";
    [SerializeField] private float walkingSpeedThreshold = 0.1f;

    [Header("Debug")]
    [SerializeField] private bool logActivity;

    private readonly Dictionary<ZoneType, float> zoneBias = new Dictionary<ZoneType, float>();
    private InmateSchedule_ScriptableObjects schedule;
    private float lingerMultiplier = 1f;
    private Inmate inmate;
    private NavMeshAgent agent;
    private float nextThink;
    private float lingerUntil;
    private float travelStarted;
    private bool isHeld;
    private float playerFreeSince;
    private PlayerController player;
    private Animator animator;
    private int walkingHash;
    private bool hasWalkingParameter;

    public Activity CurrentActivity { get; private set; } = Activity.Idle;
    public Zone TargetZone { get; private set; }
    public Meetup CurrentMeetup { get; private set; }

    public event Action<Meetup> MeetupBooked;
    public event Action<Meetup> MeetupKept;
    public event Action<Meetup> MeetupMissed;

    private void Awake()
    {
        inmate = GetComponent<Inmate>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        walkingHash = Animator.StringToHash(walkingParameter);
        hasWalkingParameter = HasBoolParameter(animator, walkingHash);
    }

    private void Start()
    {
        if (schedule == null) Initialize(InmateSchedule_ScriptableObjects.Default, 0f, 0f);
    }

    public void Initialize(InmateSchedule_ScriptableObjects sharedSchedule, float zonePreferenceVariance, float lingerVariance)
    {
        schedule = sharedSchedule != null ? sharedSchedule : InmateSchedule_ScriptableObjects.Default;

        zoneBias.Clear();
        foreach (ZoneType type in Enum.GetValues(typeof(ZoneType)))
        {
            zoneBias[type] = RollMultiplier(zonePreferenceVariance);
        }

        lingerMultiplier = RollMultiplier(lingerVariance);
    }

    public void PlaceAtStartingSpot()
    {
        if (schedule == null) Initialize(InmateSchedule_ScriptableObjects.Default, 0f, 0f);

        float hour = GameTime.Hour;

        if (!schedule.IsCurfew(hour, inmate.WakeHour))
        {
            for (int i = 0; i < destinationAttempts; i++)
            {
                if (!TryPickRoamingPoint(hour, out Vector3 point, out Zone zone)) continue;

                agent.Warp(point);
                TargetZone = zone;
                BeginLingering();
                return;
            }
        }

        if (inmate.AssignedCell != null)
        {
            agent.Warp(inmate.AssignedCell.GetSpotFor(inmate));
            TargetZone = inmate.AssignedCell.Zone;
            SetActivity(Activity.InCell);
        }
    }

    private void Update()
    {
        UpdateAnimation();

        if (schedule == null || DayManager.Instance == null) return;
        if (isHeld && !TryReleaseHold()) return;
        if (Time.time < nextThink) return;

        nextThink = Time.time + thinkInterval;
        Think();
    }

    private void UpdateAnimation()
    {
        if (!hasWalkingParameter) return;

        bool isWalking = !isHeld && agent.velocity.sqrMagnitude > walkingSpeedThreshold * walkingSpeedThreshold;
        animator.SetBool(walkingHash, isWalking);
    }

    private static bool HasBoolParameter(Animator target, int hash)
    {
        if (target == null || target.runtimeAnimatorController == null) return false;

        foreach (AnimatorControllerParameter parameter in target.parameters)
        {
            if (parameter.nameHash == hash && parameter.type == AnimatorControllerParameterType.Bool) return true;
        }
        return false;
    }

    public void HoldForPlayer()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();

        isHeld = true;
        playerFreeSince = -1f;
        KeepMeetupIfUnderway();
        if (agent.isOnNavMesh) agent.isStopped = true;

        if (player != null)
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(toPlayer);
        }
    }

    public void ReleaseHold()
    {
        isHeld = false;
        if (agent.isOnNavMesh) agent.isStopped = false;
    }

    private bool TryReleaseHold()
    {
        bool playerBusy = player != null && player.blockInputs;

        if (playerBusy)
        {
            playerFreeSince = -1f;
            return false;
        }

        if (playerFreeSince < 0f) playerFreeSince = Time.unscaledTime;
        if (Time.unscaledTime - playerFreeSince < holdReleaseDelay) return false;

        ReleaseHold();
        return true;
    }

    private void Think()
    {
        float hour = GameTime.Hour;

        if (CurrentMeetup != null && UpdateMeetup()) return;

        if (schedule.IsCurfew(hour, inmate.WakeHour))
        {
            HandleCurfew();
            return;
        }

        switch (CurrentActivity)
        {
            case Activity.Traveling:
                if (HasArrived()) BeginLingering();
                else if (GameTime.TotalHours - travelStarted > travelTimeoutHours) PickNextDestination(hour);
                break;

            case Activity.Lingering:
                if (GameTime.TotalHours >= lingerUntil) PickNextDestination(hour);
                break;

            default:
                PickNextDestination(hour);
                break;
        }
    }

    private void HandleCurfew()
    {
        if (CurrentActivity == Activity.InCell) return;

        if (CurrentActivity == Activity.ReturningToCell)
        {
            if (HasArrived()) SetActivity(Activity.InCell);
            return;
        }

        if (inmate.AssignedCell == null || !agent.isOnNavMesh)
        {
            SetActivity(Activity.InCell);
            return;
        }

        TargetZone = inmate.AssignedCell.Zone;
        agent.SetDestination(inmate.AssignedCell.GetSpotFor(inmate));
        SetActivity(Activity.ReturningToCell);
    }

    private void PickNextDestination(float hour)
    {
        for (int i = 0; i < destinationAttempts; i++)
        {
            if (!TryPickRoamingPoint(hour, out Vector3 point, out Zone zone)) continue;
            if (!TryTravelTo(point)) continue;

            TargetZone = zone;
            travelStarted = GameTime.TotalHours;
            SetActivity(Activity.Traveling);
            return;
        }

        BeginLingering();
    }

    public MeetupResponse RequestMeetup(float hourOfDay, Zone zone)
    {
        if (zone == null) return MeetupResponse.NoValidSpot;
        if (!inmate.IsAllowedIn(zone)) return MeetupResponse.ProhibitedLocation;

        for (int i = 0; i < destinationAttempts; i++)
        {
            if (!zone.TryGetRandomPoint(out Vector3 point)) continue;

            Zone zoneAtPoint = ZoneRegistry.GetZoneAt(point);
            if (zoneAtPoint != null && !inmate.IsAllowedIn(zoneAtPoint)) continue;

            return BookMeetup(hourOfDay, point, zone, null);
        }

        return MeetupResponse.NoValidSpot;
    }

    public MeetupResponse RequestMeetup(float hourOfDay, MeetingPoint spot)
    {
        if (spot == null) return MeetupResponse.NoValidSpot;
        if (!NavMesh.SamplePosition(spot.transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return MeetupResponse.NoValidSpot;

        return BookMeetup(hourOfDay, hit.position, ZoneRegistry.GetZoneAt(hit.position), spot);
    }

    public void CancelMeetup()
    {
        if (CurrentMeetup == null) return;

        CurrentMeetup = null;
        if (IsMeetupActivity()) SetActivity(Activity.Idle);
    }

    private MeetupResponse BookMeetup(float hourOfDay, Vector3 point, Zone zone, MeetingPoint spot)
    {
        if (schedule == null) Initialize(InmateSchedule_ScriptableObjects.Default, 0f, 0f);

        hourOfDay = Mathf.Repeat(hourOfDay, 24f);

        if (zone != null && !inmate.IsAllowedIn(zone)) return MeetupResponse.ProhibitedLocation;
        if (schedule.IsCurfew(hourOfDay, inmate.WakeHour)) return MeetupResponse.DuringCurfew;
        if (!CanReach(point)) return MeetupResponse.Unreachable;

        float start = GameTime.TotalHours + Mathf.Repeat(hourOfDay - GameTime.Hour, 24f);
        ZoneAccess access = zone != null ? zone.Access : ZoneAccess.Unrestricted;
        float waitEnd = start + schedule.GetMeetupWaitHours(access);
        float curfewEnd = start + (schedule.CurfewHour - hourOfDay);

        CancelMeetup();
        CurrentMeetup = new Meetup(start, Mathf.Min(waitEnd, curfewEnd), point, zone, spot);

        LogMeetup("booked", CurrentMeetup);
        MeetupBooked?.Invoke(CurrentMeetup);
        return MeetupResponse.Agreed;
    }

    private bool UpdateMeetup()
    {
        if (GameTime.TotalHours >= CurrentMeetup.EndTime)
        {
            Meetup missed = CurrentMeetup;
            CurrentMeetup = null;
            SetActivity(Activity.Idle);

            LogMeetup("missed", missed);
            MeetupMissed?.Invoke(missed);
            return false;
        }

        if (CurrentActivity == Activity.WaitingAtMeetup) return true;

        if (CurrentActivity == Activity.HeadingToMeetup)
        {
            if (HasArrived()) SetActivity(Activity.WaitingAtMeetup);
            return true;
        }

        if (GameTime.TotalHours < GetMeetupDepartureTime()) return false;

        if (!TryTravelTo(CurrentMeetup.Point) && agent.isOnNavMesh) agent.SetDestination(CurrentMeetup.Point);
        TargetZone = CurrentMeetup.Zone;
        SetActivity(Activity.HeadingToMeetup);
        return true;
    }

    private void KeepMeetupIfUnderway()
    {
        if (CurrentMeetup == null || !IsMeetupActivity()) return;

        Meetup kept = CurrentMeetup;
        CurrentMeetup = null;
        SetActivity(Activity.Idle);

        LogMeetup("kept", kept);
        MeetupKept?.Invoke(kept);
    }

    private float GetMeetupDepartureTime()
    {
        float travelHours = EstimateTravelSeconds(CurrentMeetup.Point) * GameTime.HoursPerRealSecond;
        return CurrentMeetup.StartTime - travelHours - schedule.MeetupArriveEarlyMinutes / 60f;
    }

    private float EstimateTravelSeconds(Vector3 point)
    {
        if (agent.speed <= 0f) return 0f;

        float distance = Vector3.Distance(transform.position, point);

        if (agent.isOnNavMesh)
        {
            NavMeshPath path = new NavMeshPath();
            if (agent.CalculatePath(point, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                distance = 0f;
                for (int i = 0; i < path.corners.Length - 1; i++)
                {
                    distance += Vector3.Distance(path.corners[i], path.corners[i + 1]);
                }
            }
        }

        return distance / agent.speed;
    }

    private bool CanReach(Vector3 point)
    {
        if (!agent.isOnNavMesh) return true;

        NavMeshPath path = new NavMeshPath();
        return agent.CalculatePath(point, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    private bool IsMeetupActivity()
    {
        return CurrentActivity == Activity.HeadingToMeetup || CurrentActivity == Activity.WaitingAtMeetup;
    }

    private void LogMeetup(string what, Meetup meetup)
    {
        if (!logActivity) return;

        string place = meetup.Spot != null ? meetup.Spot.DisplayName : meetup.Zone != null ? meetup.Zone.Type.ToString() : "hallway";
        Debug.Log($"INMATE ROAMING - {name} meetup {what}: {place} at {meetup.StartHourOfDay:0.00} (until {Mathf.Repeat(meetup.EndTime, 24f):0.00})");
    }

    private bool TryPickRoamingPoint(float hour, out Vector3 point, out Zone zone)
    {
        point = Vector3.zero;
        zone = null;

        if (!TryPickZoneType(schedule.GetWeightsAt(hour), out ZoneType type)) return false;
        return ZoneRegistry.TryGetRandomPoint(type, ZoneAccess.Unrestricted, out point, out zone);
    }

    public bool TryTravelTo(Vector3 point)
    {
        if (!agent.isOnNavMesh) return false;

        NavMeshPath path = new NavMeshPath();
        if (!agent.CalculatePath(point, path) || path.status != NavMeshPathStatus.PathComplete) return false;
        if (!IsPathAllowed(path)) return false;

        agent.SetPath(path);
        return true;
    }

    private bool IsPathAllowed(NavMeshPath path)
    {
        Zone startZone = ZoneRegistry.GetZoneAt(transform.position);
        Vector3[] corners = path.corners;

        for (int i = 0; i < corners.Length - 1; i++)
        {
            Vector3 from = corners[i];
            Vector3 to = corners[i + 1];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / pathCheckSpacing));

            for (int s = 1; s <= steps; s++)
            {
                Vector3 sample = Vector3.Lerp(from, to, (float)s / steps) + Vector3.up * 0.1f;
                Zone zone = ZoneRegistry.GetZoneAt(sample);
                if (zone != null && zone != startZone && !inmate.IsAllowedIn(zone)) return false;
            }
        }
        return true;
    }

    private bool TryPickZoneType(IReadOnlyList<InmateSchedule_ScriptableObjects.ZoneWeight> weights, out ZoneType type)
    {
        float total = 0f;
        foreach (InmateSchedule_ScriptableObjects.ZoneWeight entry in weights)
        {
            total += EffectiveWeight(entry);
        }

        type = default;
        if (total <= 0f) return false;

        float roll = UnityEngine.Random.value * total;
        foreach (InmateSchedule_ScriptableObjects.ZoneWeight entry in weights)
        {
            float weight = EffectiveWeight(entry);
            if (weight <= 0f) continue;

            type = entry.Zone;
            roll -= weight;
            if (roll <= 0f) return true;
        }

        return true;
    }

    private float EffectiveWeight(InmateSchedule_ScriptableObjects.ZoneWeight entry)
    {
        if (entry.Weight <= 0f) return 0f;
        if (ZoneRegistry.GetZones(entry.Zone, ZoneAccess.Unrestricted).Count == 0) return 0f;

        float bias = zoneBias.TryGetValue(entry.Zone, out float value) ? value : 1f;
        return entry.Weight * bias;
    }

    private void BeginLingering()
    {
        lingerUntil = GameTime.TotalHours + schedule.RollLingerHours() * lingerMultiplier;
        SetActivity(Activity.Lingering);
    }

    private bool HasArrived()
    {
        if (agent.pathPending) return false;
        if (agent.remainingDistance > agent.stoppingDistance + 0.1f) return false;
        return !agent.hasPath || agent.velocity.sqrMagnitude < 0.01f;
    }

    private static float RollMultiplier(float variance)
    {
        variance = Mathf.Clamp01(variance);
        return UnityEngine.Random.Range(1f - variance, 1f + variance);
    }

    private void SetActivity(Activity next)
    {
        if (next == CurrentActivity) return;
        CurrentActivity = next;

        if (logActivity)
        {
            string target = TargetZone != null ? $" -> {TargetZone.Type}" : string.Empty;
            Debug.Log($"INMATE ROAMING - {name} at {GameTime.Hour:0.00}: {next}{target}");
        }
    }
}
