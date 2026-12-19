
using UnityEngine;

public class PatrolState : IState
{
    private GuardAI guard;
    private int currentWaypointIndex;
    private bool isWaiting;
    private float waitTimer;
    private float waitStartYaw;

    public PatrolState(GuardAI guardAI)
    {
        guard = guardAI;
    }

    public void Enter()
    {
        // Continue from the waypoint the guard was going to (not always from waypoint 0)
        currentWaypointIndex = (guard.waypoints != null && guard.waypoints.Length > 0)
            ? Mathf.Clamp(guard.CurrentWaypointIndex, 0, guard.waypoints.Length - 1)
            : 0;
        isWaiting = false;
        waitTimer = 0f;

        guard.agent.speed = guard.patrolSpeed;
        guard.agent.isStopped = false;

        if (guard.waypoints == null || guard.waypoints.Length == 0)
        {
            Debug.LogError("PatrolState: No waypoints assigned to " + guard.name);
            return;
        }

        SetNextDestination();

        Debug.Log("[" + guard.name + "] Enter Patrol");
    }

    public void Tick()
    {
        if (guard.waypoints == null || guard.waypoints.Length == 0)
            return;

        if (isWaiting)
        {
            waitTimer += Time.deltaTime;
            LookAround();

            if (waitTimer >= guard.waitTime)
            {
                isWaiting = false;
                currentWaypointIndex =
                    (currentWaypointIndex + 1) % guard.waypoints.Length;
                guard.CurrentWaypointIndex = currentWaypointIndex;

                SetNextDestination();
            }

            return;
        }

        if (guard.HasArrived())
        {
            isWaiting = true;
            waitTimer = 0f;
            waitStartYaw = guard.transform.eulerAngles.y;
            guard.agent.ResetPath();
        }
    }

    public void Exit()
    {
        isWaiting = false;
        Debug.Log("[" + guard.name + "] Exit Patrol");
    }

    private void SetNextDestination()
    {
        Transform waypoint = guard.waypoints[currentWaypointIndex];

        if (waypoint != null)
        {
            guard.agent.SetDestination(waypoint.position);
        }
    }

    private void LookAround()
    {
        float duration = Mathf.Max(guard.waitTime, 0.01f);
        float t = Mathf.Clamp01(waitTimer / duration);

        float yaw = waitStartYaw +
            Mathf.Sin(t * Mathf.PI * 2f) * guard.lookAroundAngle;

        guard.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }
}