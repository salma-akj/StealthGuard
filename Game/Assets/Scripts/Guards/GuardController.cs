
using UnityEngine;
using UnityEngine.AI;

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

    private NavMeshAgent agent;
    private Animator animator;

    private int currentWaypointIndex = 0;
    private float waitTimer = 0f;
    private bool isWaiting = false;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // Get Animator from the child GUARD model.
        animator = GetComponentInChildren<Animator>();

        if (agent == null)
        {
            Debug.LogError("GuardController: NavMeshAgent is missing!");
            enabled = false;
            return;
        }

        if (animator == null)
        {
            Debug.LogError("GuardController: Animator is missing!");
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("GuardController: Guard is not on the NavMesh!");
            enabled = false;
            return;
        }

        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("GuardController: No waypoints assigned!");
            enabled = false;
            return;
        }

        ChangeState(GuardState.Patrol);
    }

    private void Update()
    {
        // Send the Guard's movement speed to the Animator.
        animator.SetFloat("Speed", agent.velocity.magnitude);

        switch (currentState)
        {
            case GuardState.Patrol:
                UpdatePatrol();
                break;

            case GuardState.Suspicious:
                // We will implement this behaviour next.
                break;

            case GuardState.Chase:
                // We will implement this behaviour later.
                break;

            case GuardState.Search:
                // We will implement this behaviour later.
                break;

            case GuardState.Return:
                // We will implement this behaviour later.
                break;
        }
    }

    private void UpdatePatrol()
    {
        if (isWaiting)
        {
            waitTimer += Time.deltaTime;

            if (waitTimer >= waitTime)
            {
                isWaiting = false;
                GoToNextWaypoint();
            }

            return;
        }

        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance)
        {
            isWaiting = true;
            waitTimer = 0f;

            Debug.Log("Guard reached waypoint " + currentWaypointIndex);
        }
    }

    private void GoToNextWaypoint()
    {
        currentWaypointIndex =
            (currentWaypointIndex + 1) % waypoints.Length;

        agent.SetDestination(
            waypoints[currentWaypointIndex].position
        );

        Debug.Log("Guard moving to waypoint " + currentWaypointIndex);
    }

    private void ChangeState(GuardState newState)
    {
        currentState = newState;

        Debug.Log("Guard state changed to: " + newState);
    }
}
