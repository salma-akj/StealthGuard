using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// VERSION 1 of the guard brain: a state machine with an ENUM and a SWITCH.
// (Version 2, with state classes behind an IState interface, comes later, for the comparison.)
// Put on the GUARD root (with NavMeshAgent, VisionSensor, HearingSensor). Remove GuardPatrol.
[RequireComponent(typeof(NavMeshAgent))]
public class GuardController : MonoBehaviour
{
    public enum GuardState
    {
        Patrol,
        Suspicious,
        Chase,
        Search,
        Return
    }

    // Raised once when a guard catches the player. GameManager listens to it (defeat).
    public static event System.Action PlayerCaught;

    // All guards in the scene (the HUD uses it to show the alert level)
    public static readonly List<GuardController> All = new List<GuardController>();
    public GuardState CurrentState => currentState;

    [Header("Guard State")]
    [SerializeField] private GuardState currentState = GuardState.Patrol;

    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float waitTime = 2f;
    [Tooltip("The guard looks left and right by this angle while waiting")]
    [SerializeField] private float lookAroundAngle = 50f;

    [Header("Speeds (m/s)")]
    [SerializeField] private float patrolSpeed = 1.3f;
    [SerializeField] private float investigateSpeed = 2f;
    [SerializeField] private float chaseSpeed = 3f;

    [Header("Suspicious (heard a noise)")]
    [SerializeField] private float suspiciousDuration = 2.5f;
    [Tooltip("Degrees per second when turning toward the noise")]
    [SerializeField] private float turnSpeed = 180f;

    [Header("Chase")]
    [SerializeField] private float catchDistance = 1.2f;
    [SerializeField] private float repathInterval = 0.15f;

    [Header("Search")]
    [Tooltip("After this many seconds of searching without contact, the guard returns to patrol")]
    [SerializeField] private float searchDuration = 10f;
    [SerializeField] private int searchPointCount = 3;
    [SerializeField] private float searchRadius = 4f;
    [SerializeField] private float searchPointWait = 2f;

    private NavMeshAgent agent;
    private Animator animator;
    private VisionSensor vision;
    private HearingSensor hearing;

    private Vector3[] patrolPoints;
    private int currentWaypointIndex = 0;
    private bool isWaiting = false;
    private float waitTimer = 0f;
    private float waitStartYaw = 0f;

    private float stateTimer = 0f;
    private Vector3 lastKnownPosition;
    private Vector3 noisePosition;
    private float repathTimer = 0f;
    private bool caught = false;

    private readonly List<Vector3> searchTargets = new List<Vector3>();
    private int searchIndex = 0;
    private bool searchWaiting = false;
    private float searchWaitTimer = 0f;

    private bool hasSpeedParam;
    private bool hasSuspiciousParam;
    private bool hasInvestigatingParam;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    // ------------------------------------------------------------------ Unity

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        vision = GetOrAdd<VisionSensor>();
        hearing = GetOrAdd<HearingSensor>();
    }

    private void OnEnable()
    {
        All.Add(this);
        if (hearing != null) hearing.NoiseHeard += OnNoiseHeard;
        AlertManager.Alerted += OnAlertReceived;
    }

    private void OnDisable()
    {
        All.Remove(this);
        if (hearing != null) hearing.NoiseHeard -= OnNoiseHeard;
        AlertManager.Alerted -= OnAlertReceived;
    }

    private void Start()
    {
        // GuardPatrol + GuardController on the same guard = two scripts fighting over the agent.
        Component oldPatrol = GetComponent("GuardPatrol");
        if (oldPatrol != null)
        {
            Debug.LogWarning("GuardController: GuardPatrol is also on this guard. Remove it in the Inspector.");
            Destroy(oldPatrol);
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;   // the NavMeshAgent moves the guard, not the animation
            CacheAnimatorParameters();
        }

        if (!EnsureOnNavMesh())
        {
            enabled = false;
            return;
        }

        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("GuardController: No waypoints assigned!");
            enabled = false;
            return;
        }

        if (AlertManager.Instance == null)
            Debug.LogWarning("GuardController: no AlertManager in the scene (guards will not warn each other).");

        BuildPatrolPoints();

        // Two guards must not block each other: different avoidance priorities
        agent.avoidancePriority = Random.Range(30, 70);

        ChangeState(GuardState.Patrol, "start of the game");
    }

    private void Update()
    {
        UpdateAnimatorSpeed();
        if (caught) return;

        switch (currentState)
        {
            case GuardState.Patrol:
                if (CheckSight()) return;
                UpdatePatrol();
                break;

            case GuardState.Suspicious:
                if (CheckSight()) return;
                UpdateSuspicious();
                break;

            case GuardState.Chase:
                UpdateChase();
                break;

            case GuardState.Search:
                if (CheckSight()) return;
                UpdateSearch();
                break;

            case GuardState.Return:
                if (CheckSight()) return;
                if (HasArrived())
                    ChangeState(GuardState.Patrol, "back on the patrol route");
                break;
        }
    }

    // ------------------------------------------------------------------ Transitions

    public void ChangeState(GuardState newState, string reason)
    {
        GuardState oldState = currentState;
        currentState = newState;
        stateTimer = 0f;
        isWaiting = false;
        searchWaiting = false;
        agent.isStopped = false;

        switch (newState)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                agent.SetDestination(patrolPoints[currentWaypointIndex]);
                break;

            case GuardState.Suspicious:
                agent.isStopped = true;     // stop and turn toward the noise
                break;

            case GuardState.Chase:
                agent.speed = chaseSpeed;
                repathTimer = 0f;
                RaiseAlert();
                break;

            case GuardState.Search:
                agent.speed = investigateSpeed;
                BeginSearch(lastKnownPosition);
                break;

            case GuardState.Return:
                agent.speed = patrolSpeed;
                currentWaypointIndex = NearestPatrolIndex();
                agent.SetDestination(patrolPoints[currentWaypointIndex]);
                break;
        }

        SetAnimatorBool(hasSuspiciousParam, "IsSuspicious", newState == GuardState.Suspicious);
        SetAnimatorBool(hasInvestigatingParam, "IsInvestigating", newState == GuardState.Search);

        Debug.Log("[" + name + "] " + oldState + " -> " + newState + ": " + reason);
    }

    // Sight spotted the player: go to Chase (from any state except Chase)
    private bool CheckSight()
    {
        if (!vision.Spotted) return false;

        lastKnownPosition = vision.LastSeenPosition;
        ChangeState(GuardState.Chase, "saw player at " + vision.DistanceToTarget.ToString("F1") + " m");
        return true;
    }

    private void OnNoiseHeard(Vector3 position, float distance)
    {
        if (caught || currentState == GuardState.Chase) return;

        if (currentState == GuardState.Search)
        {
            // A new noise must not cancel the active search route.
            Debug.Log("[" + name + "] Noise heard during Search; continuing the current search.");
            return;
        }

        noisePosition = position;

        if (currentState == GuardState.Suspicious)
        {
            // Track the newest noise without restarting the suspicious timer.
            Debug.Log("[" + name + "] Additional noise during Suspicious; updating focus without restarting the timer.");
            return;
        }

        ChangeState(GuardState.Suspicious, "heard a noise " + distance.ToString("F1") + " m away");
    }

    private void OnAlertReceived(Vector3 position, Component source)
    {
        if (caught || source == this || currentState == GuardState.Chase) return;

        lastKnownPosition = position;

        if (currentState == GuardState.Search)
        {
            // Recenter the active search without changing state or resetting its timer.
            BeginSearch(position);
            Debug.Log("[" + name + "] Search updated from alert by " + source.name +
                      "; continuing Search with its current timer.");
            return;
        }

        ChangeState(GuardState.Search, "alert from " + source.name);
    }

    private void RaiseAlert()
    {
        if (AlertManager.Instance != null)
            AlertManager.Instance.RaiseAlert(lastKnownPosition, this);
    }

    // ------------------------------------------------------------------ State behaviours

    private void UpdatePatrol()
    {
        if (isWaiting)
        {
            waitTimer += Time.deltaTime;
            LookAround(waitTimer, waitTime);

            if (waitTimer >= waitTime)
            {
                isWaiting = false;
                currentWaypointIndex = (currentWaypointIndex + 1) % patrolPoints.Length;
                agent.SetDestination(patrolPoints[currentWaypointIndex]);
            }
            return;
        }

        if (HasArrived())
        {
            isWaiting = true;
            waitTimer = 0f;
            waitStartYaw = transform.eulerAngles.y;
        }
    }

    private void UpdateSuspicious()
    {
        stateTimer += Time.deltaTime;

        // Turn toward the noise
        Vector3 direction = noisePosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        if (stateTimer >= suspiciousDuration)
        {
            lastKnownPosition = noisePosition;
            ChangeState(GuardState.Search, "noise heard, going to check it");
        }
    }

    private void UpdateChase()
    {
        // Follow the player while he is visible; keep the last known position when he is not
        if (vision.CanSeeNow)
            lastKnownPosition = vision.LastSeenPosition;

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            agent.SetDestination(SnapToNavMesh(lastKnownPosition));
        }

        // Caught?
        Vector3 delta = vision.TargetPosition - transform.position;
        delta.y = 0f;
        if (vision.CanSeeNow && delta.magnitude <= catchDistance)
        {
            Catch(delta.magnitude);
            return;
        }

        // Lost him
        if (!vision.Spotted)
        {
            ChangeState(GuardState.Search, "lost sight of the player, going to the last known position");
        }
    }

    private void UpdateSearch()
    {
        stateTimer += Time.deltaTime;

        if (stateTimer >= searchDuration)
        {
            ChangeState(GuardState.Return, "searched for " + searchDuration.ToString("F0") + " s, nothing found");
            return;
        }

        if (searchWaiting)
        {
            searchWaitTimer += Time.deltaTime;
            LookAround(searchWaitTimer, searchPointWait);

            if (searchWaitTimer >= searchPointWait)
            {
                searchWaiting = false;
                searchIndex = (searchIndex + 1) % searchTargets.Count;
                agent.SetDestination(searchTargets[searchIndex]);
            }
        }
        else if (HasArrived())
        {
            searchWaiting = true;
            searchWaitTimer = 0f;
            waitStartYaw = transform.eulerAngles.y;
        }
    }

    private void Catch(float distance)
    {
        if (caught) return;
        caught = true;

        agent.isStopped = true;
        Debug.Log("[" + name + "] caught the player at " + distance.ToString("F1") + " m");
        PlayerCaught?.Invoke();
    }

    // ------------------------------------------------------------------ Search helpers

    private void BeginSearch(Vector3 center)
    {
        searchTargets.Clear();
        for (int i = 0; i < Mathf.Max(1, searchPointCount); i++)
            searchTargets.Add(RandomPointAround(center, searchRadius));

        searchIndex = 0;
        searchWaiting = false;
        searchWaitTimer = 0f;
        agent.SetDestination(searchTargets[0]);
    }

    // A random point around the center, brought back onto the NavMesh
    private Vector3 RandomPointAround(Vector3 center, float radius)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector3 candidate = center + Random.insideUnitSphere * radius;
            candidate.y = center.y;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                return hit.position;
        }
        return SnapToNavMesh(center);
    }

    private Vector3 SnapToNavMesh(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            return hit.position;
        return position;
    }

    // ------------------------------------------------------------------ Shared helpers

    // The guard looks left and right (one sweep during 'duration')
    private void LookAround(float timer, float duration)
    {
        float t = duration > 0f ? Mathf.Clamp01(timer / duration) : 1f;
        float yaw = waitStartYaw + Mathf.Sin(t * Mathf.PI * 2f) * lookAroundAngle;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private bool HasArrived()
    {
        if (agent.pathPending) return false;

        float arriveDistance = Mathf.Max(agent.stoppingDistance + 0.1f, 0.4f);
        if (agent.remainingDistance <= arriveDistance) return true;

        // Unreachable point and the guard stopped: treat as arrived instead of waiting forever
        return agent.pathStatus != NavMeshPathStatus.PathComplete &&
               agent.velocity.sqrMagnitude < 0.01f;
    }

    private int NearestPatrolIndex()
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            float d = (patrolPoints[i] - transform.position).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    // ------------------------------------------------------------------ Setup

    private T GetOrAdd<T>() where T : Component
    {
        T component = GetComponent<T>();
        if (component == null)
        {
            Debug.LogWarning("GuardController: no " + typeof(T).Name + " on '" + name + "', adding one.");
            component = gameObject.AddComponent<T>();
        }
        return component;
    }

    private bool EnsureOnNavMesh()
    {
        if (agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            if (agent.isOnNavMesh) return true;
        }

        Debug.LogError("GuardController: the guard is not on the NavMesh. Bake it and place the guard on the blue area.");
        return false;
    }

    // Snaps waypoints to the NavMesh; waypoints that are children of the guard are detached
    private void BuildPatrolPoints()
    {
        patrolPoints = new Vector3[waypoints.Length];

        for (int i = 0; i < waypoints.Length; i++)
        {
            Transform wp = waypoints[i];

            if (wp == null)
            {
                Debug.LogWarning("GuardController: waypoint " + i + " is empty.");
                patrolPoints[i] = transform.position;
                continue;
            }

            if (wp.IsChildOf(transform))
            {
                Debug.LogWarning("GuardController: waypoint '" + wp.name + "' is a child of the guard. Move it out in the Hierarchy.");
                wp.SetParent(null, true);
            }

            Vector3 p = wp.position;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                p = hit.position;
            else
                Debug.LogWarning("GuardController: waypoint '" + wp.name + "' is too far from the NavMesh.");

            patrolPoints[i] = p;
        }
    }

    // ------------------------------------------------------------------ Animator

    private void CacheAnimatorParameters()
    {
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == "Speed") hasSpeedParam = true;
            else if (p.name == "IsSuspicious") hasSuspiciousParam = true;
            else if (p.name == "IsInvestigating") hasInvestigatingParam = true;
        }
    }

    private void UpdateAnimatorSpeed()
    {
        if (animator == null || !hasSpeedParam) return;
        animator.SetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    private void SetAnimatorBool(bool exists, string parameter, bool value)
    {
        if (animator != null && exists)
            animator.SetBool(parameter, value);
    }

    // ------------------------------------------------------------------ Debug

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(lastKnownPosition, 0.4f);

        Gizmos.color = Color.cyan;
        foreach (Vector3 p in searchTargets)
            Gizmos.DrawWireSphere(p, 0.3f);
    }
}
