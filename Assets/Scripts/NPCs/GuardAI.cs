using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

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
    [SerializeField] private float waypointWaitTime = 2.0f;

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
    [SerializeField] private float catchDistance = 1.8f;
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

    [Header("Detection & Penalties")]
    [SerializeField] private int contrabandPenalty = 10;
    [SerializeField] private int trespassPenalty = 20;

    private static Coroutine activeRestrictedWarningCoroutine;
    private static bool isRestrictedWarningActive = false;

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

    public PrisonZone AssignedZone { get; private set; }
    public IReadOnlyList<Transform> Waypoints { get; private set; }

    public GuardState CurrentState { get; private set; } = GuardState.Patrolling;
    private int currentWaypointIndex = 0;
    private bool isWaiting = false;
    private float currentChaseTimer = 0f;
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

    private void UpdateSuspicionModifier()
    {
        if (detection == null) return;

        PrisonZone playerZone = PrisonZone.CurrentPlayerZone;
        detection.locationModifier = playerZone != null && playerZone.SecurityLevel != null
            ? playerZone.SecurityLevel.SuspicionMultiplier
            : suspicionOutsideZones;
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
        yield return new WaitForSeconds(waypointWaitTime);

        currentWaypointIndex = (currentWaypointIndex + 1) % Waypoints.Count;
        MoveToWaypoint();

        isWaiting = false;
        waitCoroutine = null;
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
        timeWithoutLineOfSight = 0f;

        if (chaseTarget != null)
        {
            lastKnownPosition = chaseTarget.position;
        }

        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(chaseTarget.position);
        }
    }

    private void UpdateChase()
    {
        if (chaseTarget == null)
        {
            // lost the target, search around last position
            if (detection != null) detection.ClearAlert(suspicionAfterLosingSight);
            StartSearching(lastKnownPosition);
            return;
        }

        currentChaseTimer += Time.deltaTime;

        bool canSeeTarget = HasLineOfSightTo(chaseTarget);

        if (canSeeTarget)
        {
            timeWithoutLineOfSight = 0f;
            lastKnownPosition = chaseTarget.position;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(chaseTarget.position);
            }
        }
        else
        {
            timeWithoutLineOfSight += Time.deltaTime;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(lastKnownPosition);
            }

            if (timeWithoutLineOfSight >= loseSightDuration)
            {
                Debug.Log($"[GuardAI] {name} lost line of sight! Searching last known position.");
                if (detection != null) detection.ClearAlert(suspicionAfterLosingSight);
                StartSearching(lastKnownPosition);
                return;
            }
        }

        if (canSeeTarget && currentChaseTimer >= chaseStartGraceTime)
        {
            float distanceToTarget = Vector3.Distance(transform.position, chaseTarget.position);
            if (distanceToTarget <= catchDistance)
            {
                Debug.Log("[GuardAI] Guard caught the player!");
                postCatchCooldown = 4f;
                EnterPatrolState();
                if (detection != null) detection.ClearAlert(0f);
                Detected();
            }
        }
    }

    private bool HasLineOfSightTo(Transform target)
    {
        if (target == null) return false;

        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 destination = target.position + Vector3.up * eyeHeight;

        if (Vector3.Distance(origin, destination) > chaseSightRange)
        {
            return false;
        }

        bool blockedByWall = Physics.Linecast(origin, destination, out RaycastHit hit, obstacleMask, QueryTriggerInteraction.Ignore);

        if (blockedByWall)
        {
            if (hit.transform == target || hit.transform.IsChildOf(target))
            {
                return true;
            }
            return false;
        }
        return true;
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

        // restricted zone
        if (security != null && security.AllowWarning && !security.IsSafeZone)
        {
            if (!isRestrictedWarningActive)
            {
                activeRestrictedWarningCoroutine = StartCoroutine(RestrictedZoneCountdownRoutine(
                    playerController,
                    playerMoney,
                    security.WarningDuration
                ));
            }
        }
    }


    private IEnumerator RestrictedZoneCountdownRoutine(PlayerController player, PlayerMoney money, float duration)
    {
        isRestrictedWarningActive = true;
        float timer = duration;

        while (timer > 0f)
        {
            yield return new WaitForSeconds(1f);
            timer -= 1f;

            // Cancel warning if the player returns to an Unrestricted (Safe) zone in time
            if (PrisonZone.CurrentPlayerZone != null &&
                PrisonZone.CurrentPlayerZone.SecurityLevel != null &&
                PrisonZone.CurrentPlayerZone.SecurityLevel.IsSafeZone)
            {
                isRestrictedWarningActive = false;
                activeRestrictedWarningCoroutine = null;
                yield break;
            }
        }

        // Timer expired while still outside an Unrestricted zone -> Escalate
        isRestrictedWarningActive = false;
        activeRestrictedWarningCoroutine = null;

        ApplyPenalty(money, trespassPenalty);
        TeleportPlayerToClosestSafeZone(player);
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

        if (activeRestrictedWarningCoroutine != null)
        {
            StopCoroutine(activeRestrictedWarningCoroutine);
            activeRestrictedWarningCoroutine = null;
            isRestrictedWarningActive = false;
        }

        PrisonZone safeZone = GuardManager.Instance != null
            ? GuardManager.Instance.GetClosestSafeZone(player.transform.position)
            : null;

        if (safeZone != null)
        {
            Transform dest = safeZone.GetSpawnPoint(0);
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = dest.position;
            if (cc != null) cc.enabled = true;
        }
        else
        {
            Debug.LogWarning("[GuardAI] No PrisonZone with IsSafeZone = true found in scene!");
        }
    }

}

