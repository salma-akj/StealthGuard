
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class GuardPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float waitTime = 2f;

    private NavMeshAgent agent;
    private int currentWaypointIndex = 0;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            Debug.LogError("GuardPatrol: No NavMeshAgent found!");
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("GuardPatrol: Guard is not on the NavMesh!");
            enabled = false;
            return;
        }

        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("GuardPatrol: No waypoints assigned!");
            enabled = false;
            return;
        }

        StartCoroutine(PatrolLoop());
    }

    private IEnumerator PatrolLoop()
    {
        while (true)
        {
            Transform target = waypoints[currentWaypointIndex];

            Debug.Log("Guard is moving to " + target.name);

            agent.SetDestination(target.position);

            // Wait until the guard reaches the waypoint.
            while (agent.pathPending ||
                   agent.remainingDistance > agent.stoppingDistance)
            {
                yield return null;
            }

            Debug.Log("Guard reached " + target.name);

            // Wait before moving to the next waypoint.
            yield return new WaitForSeconds(waitTime);

            // Move to the next waypoint.
            currentWaypointIndex =
                (currentWaypointIndex + 1) % waypoints.Length;
        }
    }
}
