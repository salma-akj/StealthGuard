using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// ONE script for the guard: patrol + states.
// Do NOT keep GuardPatrol on the same guard: two scripts giving orders to one NavMeshAgent make it jitter.
[RequireComponent(typeof(NavMeshAgent))]
public class GuardController : MonoBehaviour
{
    // All possible states of the guard.
    public enum GuardState
    {
        Patrol,
        Suspicious,
        Chase,
        Search,
        Return
    }

    [Header("Guard State")]
    [SerializeField] private GuardState currentState = GuardState.Patrol;

    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float waitTime = 2f;
    [Tooltip("The guard looks left and right by this angle while waiting at a waypoint")]
    [SerializeField] private float lookAroundAngle = 50f;

    [Header("Speeds (m/s)")]
    [SerializeField] private float patrolSpeed = 1.3f;
    [SerializeField] private float investigateSpeed = 2f;
    [SerializeField] private float chaseSpeed = 3f;

    [Header("Timings")]
    [SerializeField] private float suspiciousDuration = 3f;
    [SerializeField] private float searchDuration = 5f;

    [Header("Debug")]
    [Tooltip("Keys 1 = Patrol, 2 = Suspicious, 3 = Search")]
    [SerializeField] private bool enableKeyboardTests = true;

    private NavMeshAgent agent;
    private Animator animator;

    private Vector3[] patrolPoints;
    private int currentWaypointIndex = 0;

    private bool isWaiting = false;
    private float waitTimer = 0f;
    private float waitStartYaw = 0f;
    private float stateTimer = 0f;

    private bool hasSpeedParam;
    private bool hasSuspiciousParam;
    private bool hasInvestigatingParam;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        // GuardPatrol + GuardController on the same guard = two scripts fighting over the agent.
        Component oldPatrol = GetComponent("GuardPatrol");
        if (oldPatrol != null)
        {
            Debug.LogWarning("GuardController: GuardPatrol is also on this guard. " +
                             "Remove it in the Inspector (it fights with this script).");
            Destroy(oldPatrol);
        }

        if (animator != null)
        {
            // The NavMeshAgent moves the guard. Root motion would push the model on top of that = jitter.
            animator.applyRootMotion = false;
            CacheAnimatorParameters();
        }
        else
        {
            Debug.LogWarning("GuardController: no Animator found (the guard will move without animation).");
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

        BuildPatrolPoints();
        ChangeState(GuardState.Patrol);
    }

    private void Update()
    {
        UpdateAnimatorSpeed();

        if (enableKeyboardTests)
            HandleKeyboardTests();

        switch (currentState)
        {
            case GuardState.Patrol:
                UpdatePatrol();
                break;

            case GuardState.Suspicious:
                stateTimer += Time.deltaTime;
                if (stateTimer >= suspiciousDuration)
                    ChangeState(GuardState.Return);
                break;

            case GuardState.Search:
                stateTimer += Time.deltaTime;
                if (stateTimer >= searchDuration)
                    ChangeState(GuardState.Return);
                break;

            case GuardState.Chase:
                // To do: chasing is driven by the vision script (set agent destination to the player).
                break;

            case GuardState.Return:
                if (HasArrived())
                    ChangeState(GuardState.Patrol);
                break;
        }
    }

    // ---------------------------------------------------------------- Patrol

    private void UpdatePatrol()
    {
        if (isWaiting)
        {
            waitTimer += Time.deltaTime;

            // Look around while waiting (one full left-right sweep during waitTime).
            float t = waitTime > 0f ? Mathf.Clamp01(waitTimer / waitTime) : 1f;
            float yaw = waitStartYaw + Mathf.Sin(t * Mathf.PI * 2f) * lookAroundAngle;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (waitTimer >= waitTime)
            {
                isWaiting = false;
                GoToNextWaypoint();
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

    private void GoToNextWaypoint()
    {
        currentWaypointIndex = (currentWaypointIndex + 1) % patrolPoints.Length;
        agent.SetDestination(patrolPoints[currentWaypointIndex]);
    }

    // Robust arrival test: works with stopping distance 0, and does not hang forever on a blocked path.
    private bool HasArrived()
    {
        if (agent.pathPending) return false;

        float arriveDistance = Mathf.Max(agent.stoppingDistance + 0.1f, 0.4f);
        if (agent.remainingDistance <= arriveDistance) return true;

        // Waypoint unreachable (partial path) and the guard stopped: treat as arrived.
        return agent.pathStatus != NavMeshPathStatus.PathComplete &&
               agent.velocity.sqrMagnitude < 0.01f;
    }

    // ---------------------------------------------------------------- States

    public void ChangeState(GuardState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        isWaiting = false;
        agent.isStopped = false;

        switch (newState)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                agent.SetDestination(patrolPoints[currentWaypointIndex]);
                break;

            case GuardState.Suspicious:
                agent.isStopped = true;           // stop and look
                break;

            case GuardState.Search:
                agent.speed = investigateSpeed;
                agent.isStopped = true;           // to do: walk to the last known position
                break;

            case GuardState.Chase:
                agent.speed = chaseSpeed;
                break;

            case GuardState.Return:
                agent.speed = patrolSpeed;
                agent.SetDestination(patrolPoints[currentWaypointIndex]);
                break;
        }

        SetAnimatorBool(hasSuspiciousParam, "IsSuspicious", newState == GuardState.Suspicious);
        SetAnimatorBool(hasInvestigatingParam, "IsInvestigating", newState == GuardState.Search);

        Debug.Log("Guard state changed to: " + newState);
    }

    // ---------------------------------------------------------------- Setup helpers

    // Puts the guard on the NavMesh if it is slightly off it (instead of disabling the script).
    private bool EnsureOnNavMesh()
    {
        if (agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            if (agent.isOnNavMesh) return true;
        }

        Debug.LogError("GuardController: the guard is not on the NavMesh. " +
                       "Bake the NavMesh (Navigation window) and place the guard on the blue area.");
        return false;
    }

    // Snaps every waypoint to the NavMesh. Waypoints that are CHILDREN of the guard are detached:
    // otherwise they move with the guard and it chases its own targets forever.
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
                Debug.LogWarning("GuardController: waypoint '" + wp.name + "' is a child of the guard. " +
                                 "Move it out of the guard in the Hierarchy.");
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

    // ---------------------------------------------------------------- Animator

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

        // Smoothed: the animation does not flicker when the agent speed wobbles around a threshold.
        animator.SetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    private void SetAnimatorBool(bool exists, string parameter, bool value)
    {
        if (animator != null && exists)
            animator.SetBool(parameter, value);
    }

    // ---------------------------------------------------------------- Debug keys (new Input System)

    private void HandleKeyboardTests()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.digit1Key.wasPressedThisFrame) ChangeState(GuardState.Patrol);
        if (kb.digit2Key.wasPressedThisFrame) ChangeState(GuardState.Suspicious);
        if (kb.digit3Key.wasPressedThisFrame) ChangeState(GuardState.Search);
    }
}