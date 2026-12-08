using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

public enum GuardState
{
    Patrolling,
    Searching,
    Chasing
}

[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour, IInteractable
{
    [Header("Movement Speeds")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float chaseSpeed = 5.5f;

    [Header("Patrol Settings")]
    [SerializeField] private float waypointTolerance = 1.0f;
    [Tooltip("Shortest wait at a waypoint before heading to the next one, in seconds")]
    [FormerlySerializedAs("waypointWaitTime")]
    [Min(0f)] [SerializeField] private float minWaypointWaitTime = 2.0f;
    [Tooltip("Longest wait at a waypoint before heading to the next one, in seconds. Each wait is a random time between min and max")]
    [Min(0f)] [SerializeField] private float maxWaypointWaitTime = 6.0f;

    [Header("Search Settings")]
    [SerializeField] private float searchDuration = 5.0f;
    [SerializeField] private float searchTurnSpeed = 120f;

    [Header("Line of sight / Escape Settings")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private float loseSightDuration = 2.5f;
    [SerializeField] private float chaseSightRange = 20f;

    [Header("Zone Config")]
    [SerializeField] private PrisonZone initialZone;
    private bool isInitialized = false;

    [Header("Chase & Testing Settings")]
    [Tooltip("Horizontal distance at which the guard grabs the player")]
    [SerializeField] private float catchDistance = 1.8f;
    [Tooltip("How far above or below the guard the player can be and still be grabbed, e.g. standing on a table")]
    [Min(0f)] [SerializeField] private float catchReachHeight = 2.5f;
    [Tooltip("When the player is somewhere guards can't walk (on furniture, mid-jump), the guard runs to the last walkable spot the player stood on and grabs them if they're within this distance")]
    [Min(0f)] [SerializeField] private float offNavMeshCatchRadius = 3f;
    [Tooltip("How close the player's feet must be to walkable ground to count as standing on the NavMesh")]
    [Min(0.1f)] [SerializeField] private float onNavMeshTolerance = 0.75f;
    [Tooltip("Log chase distances twice a second while chasing")]
    [SerializeField] private bool debugCatch = false;
    [SerializeField] private bool chaseOnInteract = false;
    [SerializeField] private float chaseStartGraceTime = 1.5f;
    [Tooltip("Only used by guards without a GuardDetection: chase whenever the player is in this guard's zone and within Auto Detect Range")]
    [SerializeField] private bool autoChaseWhenPlayerInZone= true;
    [SerializeField] private float autoDetectRange = 12f;

    [Header("Stealth (GuardDetection)")]
    [Tooltip("Suspicion multiplier when the player isn't inside any PrisonZone, e.g. hallways")]
    [Min(0f)]
    [SerializeField] private float suspicionOutsideZones = 0f;
    [Tooltip("Suspicion left on the meter when a chase ends because the guard lost sight of the player")]
    [Range(0f, 100f)]
    [SerializeField] private float suspicionAfterLosingSight = 50f;
    [Tooltip("Suspicion multiplier while the guard can see the player holding contraband (the selected hotbar item). Used anywhere, even in Unrestricted zones; a stricter zone's multiplier wins if it's higher")]
    [Min(0f)]
    [SerializeField] private float heldContrabandSuspicion = 1.5f;

    [Header("Animation")]
    [SerializeField] private string walkingParameter = "isWalking";
    [SerializeField] private float walkingSpeedThreshold = 0.1f;

    [Header("Detection & Penalties")]
    [SerializeField] private int contrabandPenalty = 10;
    [SerializeField] private int trespassPenalty = 20;

    public bool canInteract { get; set; } = true;
    public string[] denyText { get; set; } = new string[] { "Move along." };

    // testing hooks

    public void Interact()
    {
        if (chaseOnInteract)
        {
            TestStartChase();
        }
        else
        {
            Detected();
        }
    }

    [ContextMenu("Test: Start Chasing Player")]
    public void TestStartChase()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            Debug.Log($"[GuardAI] {name} started chasing {player.name}!");
            StartChasing(player.transform);
        }
        else
        {
            Debug.LogWarning("[GuardAI] No PlayerController found in scene to chase!");
        }
    }

    [ContextMenu("Test: Search Near Player (Simulates Rock Throw)")]
    public void TestSearchNearPlayer()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            Vector3 pos = player.transform.position;
            Debug.Log($"[GuardAI] {name} investigating coordinates ({pos.x}, {pos.y}, {pos.z})");
            StartSearching(pos.x, pos.y, pos.z);
        }
    }

    [ContextMenu("Test: Return to Patrol")]
    public void TestReturnToPatrol()
    {
        StartPatrolling();
    }




    private NavMeshAgent agent;
    private PlayerController cachedPlayer;
    private GuardDetection detection;
    private PlayerInventory playerInventoryCache;
    private Animator animator;
    private int walkingHash;
    private bool hasWalkingParameter;

    public PrisonZone AssignedZone { get; private set; }
    public IReadOnlyList<Transform> Waypoints { get; private set; }

    public GuardState CurrentState { get; private set; } = GuardState.Patrolling;
    private int currentWaypointIndex = 0;
    private bool isWaiting = false;
    private float currentChaseTimer = 0f;
    private float nextCatchDebugTime;
    private Vector3 chaseDestination;
    private bool hasChaseDestination;
    private Vector3 lastPlayerNavMeshPosition;
    private bool hasPlayerNavMeshPosition;
    private float postCatchCooldown = 0f;

    private Vector3 lastKnownPosition;
    private float timeWithoutLineOfSight = 0f;

    private Coroutine searchCoroutine;
    private Coroutine waitCoroutine;

    private Transform chaseTarget;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        cachedPlayer = FindAnyObjectByType<PlayerController>();

        animator = GetComponentInChildren<Animator>();
        walkingHash = Animator.StringToHash(walkingParameter);
        hasWalkingParameter = HasBoolParameter(animator, walkingHash);

        detection = GetComponent<GuardDetection>();
        if (detection != null)
        {
            detection.onSpotted.AddListener(HandleSpotted);
            detection.onHeardNoise.AddListener(HandleHeardNoise);
        }

        if (!isInitialized && initialZone != null)
        {
            InitializeGuard(initialZone);
        }
    }

    public void InitializeGuard(PrisonZone zone)
    {
        isInitialized = true;
        AssignedZone = zone;
        Waypoints = zone != null ? zone.RoamWaypoints : null;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        agent.speed = walkSpeed;

        if (Waypoints != null && Waypoints.Count > 0)
        {
            currentWaypointIndex = Random.Range(0, Waypoints.Count);
            MoveToWaypoint();
        }
        else if (agent.isOnNavMesh)
        {
            agent.SetDestination(transform.position);
        }
        EnterPatrolState();
    }

    private void OnDestroy()
    {
        if (detection != null)
        {
            detection.onSpotted.RemoveListener(HandleSpotted);
            detection.onHeardNoise.RemoveListener(HandleHeardNoise);
        }
    }

    // Update is called once per frame
    void Update()
    {
        UpdateSuspicionModifier();
        UpdateAnimation();

        if (postCatchCooldown > 0f)
        {
            postCatchCooldown -= Time.deltaTime;
        }

        switch (CurrentState)
        {
            case GuardState.Patrolling:
                UpdatePatrol();
                CheckZoneTresspass();
                break;
            case GuardState.Chasing:
                UpdateChase();
                break;
            case GuardState.Searching:
                CheckZoneTresspass();
                break;
        }
    }

    private void UpdateAnimation()
    {
        if (!hasWalkingParameter) return;

        bool isWalking = agent.isOnNavMesh && !agent.isStopped
            && agent.velocity.sqrMagnitude > walkingSpeedThreshold * walkingSpeedThreshold;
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

    private void UpdateSuspicionModifier()
    {
        if (detection == null) return;

        PrisonZone playerZone = PrisonZone.CurrentPlayerZone;
        float modifier = playerZone != null && playerZone.SecurityLevel != null
            ? playerZone.SecurityLevel.SuspicionMultiplier
            : suspicionOutsideZones;

        if (IsPlayerHoldingContraband()) modifier = Mathf.Max(modifier, heldContrabandSuspicion);

        detection.locationModifier = modifier;
    }

    private bool IsPlayerHoldingContraband()
    {
        if (playerInventoryCache == null) playerInventoryCache = FindAnyObjectByType<PlayerInventory>();
        if (playerInventoryCache == null || playerInventoryCache.inventory == null || playerInventoryCache.Size == 0) return false;

        int slot = Mathf.Clamp(playerInventoryCache.selectedInventorySlot, 0, playerInventoryCache.Size - 1);
        return Contraband.IsContraband(playerInventoryCache.GetItem(slot));
    }

    private void HandleSpotted(Transform target)
    {
        if (postCatchCooldown > 0f)
        {
            detection.ClearAlert(0f);
            return;
        }

        if (CurrentState == GuardState.Chasing) return;

        Debug.Log($"[GuardAI] {name} spotted the player!");
        StartChasing(target);
    }

    private void HandleHeardNoise(Vector3 position)
    {
        if (CurrentState == GuardState.Chasing) return;

        Debug.Log($"[GuardAI] {name} heard a noise and is investigating.");
        StartSearching(position);
    }

    private void CheckZoneTresspass() 
    {
        if (detection != null) return;
        if (!autoChaseWhenPlayerInZone || postCatchCooldown > 0f) return;
        if (AssignedZone == null || AssignedZone.SecurityLevel == null) return;

        // dont chase, safe zone
        if (AssignedZone.SecurityLevel.IsSafeZone) return;

        if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<PlayerController>();
        if (cachedPlayer == null) return;

        
        bool playerInMyZoneTrigger = PrisonZone.CurrentPlayerZone == AssignedZone;
        float distToPlayer = Vector3.Distance(transform.position, cachedPlayer.transform.position);

        if (playerInMyZoneTrigger && distToPlayer <= autoDetectRange)
        {
            Debug.Log($"[GuardAI] {name} spotted player trespassing in {AssignedZone.ZoneName} ({AssignedZone.SecurityLevel.LevelName})!");
            StartChasing(cachedPlayer.transform);
        }
    }

    // patrolling state

    public void StartPatrolling()
    {
        EnterPatrolState();
    }

    private void EnterPatrolState()
    {
        StopActiveCoroutines();
        CurrentState = GuardState.Patrolling;
        chaseTarget = null;
        agent.speed = walkSpeed;
        if (agent.isOnNavMesh) agent.isStopped = false;
        if (detection != null) detection.ClearAlert();

        MoveToWaypoint();
    }

    private void UpdatePatrol()
    {
        if (Waypoints == null || Waypoints.Count == 0 || isWaiting) return;
        if (!agent.isOnNavMesh) return;

        if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
        {
            waitCoroutine = StartCoroutine(WaitAtWaypointRoutine());
        }
    }

    private IEnumerator WaitAtWaypointRoutine()
    {
        isWaiting = true;
        float waitTime = Random.Range(minWaypointWaitTime, Mathf.Max(minWaypointWaitTime, maxWaypointWaitTime));
        yield return new WaitForSeconds(waitTime);

        currentWaypointIndex = PickNextWaypointIndex();
        MoveToWaypoint();

        isWaiting = false;
        waitCoroutine = null;
    }

    private int PickNextWaypointIndex()
    {
        if (Waypoints == null || Waypoints.Count <= 1) return 0;

        int next = Random.Range(0, Waypoints.Count - 1);
        return next >= currentWaypointIndex ? next + 1 : next;
    }

    private void MoveToWaypoint()
    {
        if (Waypoints != null && Waypoints.Count > 0 && Waypoints[currentWaypointIndex] != null)
        {
            agent.SetDestination(Waypoints[currentWaypointIndex].position);
        }
    }


    // chasing state

    public void StartChasing(Transform target)
    {
        StopActiveCoroutines();
        chaseTarget = target;
        CurrentState = GuardState.Chasing;
        agent.speed = chaseSpeed;
        currentChaseTimer = 0f;
        hasChaseDestination = false;
        hasPlayerNavMeshPosition = false;
        timeWithoutLineOfSight = 0f;

        if (chaseTarget != null)
        {
            lastKnownPosition = chaseTarget.position;
        }

        if (agent.isOnNavMesh) agent.isStopped = false;
        if (chaseTarget != null) MoveTo(FallbackChasePoint(chaseTarget));
    }

    private void UpdateChase()
    {
        if (chaseTarget == null)
        {
            if (detection != null) detection.ClearAlert(suspicionAfterLosingSight);
            StartSearching(lastKnownPosition);
            return;
        }

        currentChaseTimer += Time.deltaTime;

        bool playerOnNavMesh = TryGetPlayerNavMeshPosition(chaseTarget, out Vector3 playerNavMeshPosition);
        if (playerOnNavMesh)
        {
            lastPlayerNavMeshPosition = playerNavMeshPosition;
            hasPlayerNavMeshPosition = true;
        }

        Vector3 chasePoint = playerOnNavMesh ? playerNavMeshPosition : FallbackChasePoint(chaseTarget);

        bool canSeeTarget = HasLineOfSightTo(chaseTarget);
        bool besideTakeoffSpot = !playerOnNavMesh && hasPlayerNavMeshPosition && Vector3.Distance(lastPlayerNavMeshPosition, chaseTarget.position) <= offNavMeshCatchRadius * 2f;

        if (canSeeTarget || besideTakeoffSpot)
        {
            timeWithoutLineOfSight = 0f;
            lastKnownPosition = chasePoint;
            MoveTo(chasePoint);
        }
        else
        {
            timeWithoutLineOfSight += Time.deltaTime;
            MoveTo(lastKnownPosition);

            if (timeWithoutLineOfSight >= loseSightDuration)
            {
                Debug.Log($"[GuardAI] {name} lost line of sight! Searching last known position.");
                if (detection != null) detection.ClearAlert(suspicionAfterLosingSight);
                StartSearching(lastKnownPosition);
                return;
            }
        }

        Vector3 offset = chaseTarget.position - transform.position;
        float distance = offset.magnitude;
        float verticalDistance = Mathf.Abs(offset.y);
        offset.y = 0f;
        float horizontalDistance = offset.magnitude;

        if (debugCatch && Time.time >= nextCatchDebugTime)
        {
            nextCatchDebugTime = Time.time + 0.5f;
            Debug.Log($"[GuardAI] {name} chase: sees player {canSeeTarget}, player on NavMesh {playerOnNavMesh}, distance {distance:0.00} m (horizontal {horizontalDistance:0.00}, vertical {verticalDistance:0.00}), heading to {chasePoint}");
        }

        if (currentChaseTimer < chaseStartGraceTime) return;

        bool grabbed = canSeeTarget && horizontalDistance <= catchDistance && verticalDistance <= catchReachHeight;
        bool grabbedOffNavMesh = !playerOnNavMesh && distance <= offNavMeshCatchRadius;
        if (grabbed || grabbedOffNavMesh) CatchPlayer();
    }

    private Vector3 FallbackChasePoint(Transform target)
    {
        if (hasPlayerNavMeshPosition) return lastPlayerNavMeshPosition;
        if (NavMesh.SamplePosition(FeetOf(target), out NavMeshHit hit, offNavMeshCatchRadius, agent.areaMask)) return hit.position;
        return target.position;
    }

    private void MoveTo(Vector3 point)
    {
        if (!agent.isOnNavMesh) return;
        if (hasChaseDestination && (chaseDestination - point).sqrMagnitude < 0.25f) return;

        hasChaseDestination = agent.SetDestination(point);
        chaseDestination = point;
    }

    private bool TryGetPlayerNavMeshPosition(Transform target, out Vector3 navMeshPosition)
    {
        navMeshPosition = target.position;
        if (!NavMesh.SamplePosition(FeetOf(target), out NavMeshHit hit, onNavMeshTolerance, agent.areaMask)) return false;

        navMeshPosition = hit.position;
        return true;
    }

    private static Vector3 FeetOf(Transform target)
    {
        Collider body = target.GetComponent<Collider>();
        if (body == null) return target.position;
        Bounds bounds = body.bounds;
        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    private void CatchPlayer()
    {
        Debug.Log("[GuardAI] Guard caught the player!");
        postCatchCooldown = 4f;
        EnterPatrolState();
        if (detection != null) detection.ClearAlert(0f);
        Detected();
    }

    private bool HasLineOfSightTo(Transform target)
    {
        if (target == null) return false;

        Vector3 origin = transform.position + Vector3.up * eyeHeight;

        PlayerController player = target.GetComponent<PlayerController>();
        if (player != null)
        {
            foreach (Vector3 point in player.GetDetectionPoints())
            {
                if (CanSeePoint(origin, point, target)) return true;
            }
            return false;
        }

        return CanSeePoint(origin, target.position + Vector3.up * eyeHeight, target);
    }

    private bool CanSeePoint(Vector3 origin, Vector3 point, Transform target)
    {
        if (Vector3.Distance(origin, point) > chaseSightRange) return false;
        if (!Physics.Linecast(origin, point, out RaycastHit hit, obstacleMask, QueryTriggerInteraction.Ignore)) return true;
        return hit.transform == target || hit.transform.IsChildOf(target) || hit.transform == transform || hit.transform.IsChildOf(transform);
    }

    // searching state

    public void StartSearching(Vector3 searchLocation)
    {
        StopActiveCoroutines();
        CurrentState = GuardState.Searching;
        chaseTarget = null;
        agent.speed = walkSpeed;

        searchCoroutine = StartCoroutine(SearchRoutine(searchLocation));
    }

    public void StartSearching(float x, float y, float z)
    {
        StartSearching(new Vector3(x, y, z));
    }

    private IEnumerator SearchRoutine(Vector3 targetLocation)
    {
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(targetLocation);
        }
 
        while (agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > waypointTolerance))
        {
            if (agent.pathStatus == NavMeshPathStatus.PathPartial || agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                break;
            }
            yield return null;
        }

        // stop and look around;
        if (agent.isOnNavMesh) agent.isStopped = true;
        float elapsed = 0f;

        while (elapsed < searchDuration)
        {
            float lookAngle = Mathf.Sin(elapsed * 2f) * searchTurnSpeed * Time.deltaTime;
            transform.Rotate(Vector3.up, lookAngle);

            elapsed += Time.deltaTime;
            yield return null;
        }

        // timer elapsed, return to patrolling
        EnterPatrolState();
    }

    private void StopActiveCoroutines()
    {
        if (searchCoroutine != null)
        {
            StopCoroutine(searchCoroutine);
            searchCoroutine = null;
        }
        if (waitCoroutine != null)
        {
            StopCoroutine(waitCoroutine);
            waitCoroutine = null;
        }

        isWaiting = false;
    }


    public void Detected()
    {
        PlayerController playerController = cachedPlayer != null ? cachedPlayer : FindAnyObjectByType<PlayerController>();
        PlayerInventory playerInventory = FindAnyObjectByType<PlayerInventory>();
        PlayerMoney playerMoney = FindAnyObjectByType<PlayerMoney>();

        if (playerController == null)
        {
            Debug.LogWarning("[GuardAI] PlayerController not found in scene!");
            return;
        }

        PrisonZone currentZone = PrisonZone.CurrentPlayerZone != null ? PrisonZone.CurrentPlayerZone : AssignedZone;
        SecurityLevel security = currentZone != null ? currentZone.SecurityLevel : null;

        // prohibited zone
        if (security != null && security.ImmediatePenalty)
        {
            ApplyPenalty(playerMoney, trespassPenalty);
            bool foundContraband = PerformShakedown(playerInventory, playerMoney);
            TeleportPlayerToClosestSafeZone(playerController);
            return;
        }

        // every catch includes a search of the whole inventory, so swapping items mid-chase doesn't hide anything
        if (PerformShakedown(playerInventory, playerMoney))
        {
            Debug.Log($"[GuardAI] {name} searched the player and confiscated contraband.");
        }

        // restricted zone: first catch is a warning, getting caught again while warned is punished straight away
        if (security != null && security.AllowWarning && !security.IsSafeZone)
        {
            TrespassWarning warning = TrespassWarning.Instance;
            if (warning.IsActive)
            {
                ApplyPenalty(playerMoney, trespassPenalty);
                TeleportPlayerToClosestSafeZone(playerController);
            }
            else
            {
                warning.Begin(security.WarningDuration, trespassPenalty, AssignedZone);
            }
        }
    }


    private bool PerformShakedown(PlayerInventory inv, PlayerMoney money)
    {
        if (inv == null) return false;

        int confiscatedCount = 0;

        for (int i = 0; i < inv.Size; i++)
        {
            GameObject itemObj = inv.GetItem(i);
            if (itemObj != null && Contraband.IsContraband(itemObj))
            {
                // Clears inventory slot, updates UI slot sprite, and clears itemInHand if selected
                inv.RemoveItemFromSlot(i);
                Destroy(itemObj);
                confiscatedCount++;
            }
        }

        if (confiscatedCount > 0)
        {
            ApplyPenalty(money, contrabandPenalty);
            return true;
        }

        return false;
    }

    private void ApplyPenalty(PlayerMoney playerMoney, int flatAmount)
    {
        if (playerMoney != null)
        {
            playerMoney.CurrentMoney -= Mathf.Abs(flatAmount);
        }
    }

    public void TeleportPlayerToClosestSafeZone(PlayerController player)
    {
        if (player == null) return;

        TrespassWarning.CancelIfActive();

        if (GuardManager.Instance == null)
        {
            Debug.LogWarning("[GuardAI] No GuardManager in the scene; can't teleport the player.");
            return;
        }
        GuardManager.Instance.TeleportPlayerForZone(player, AssignedZone);
    }

}

