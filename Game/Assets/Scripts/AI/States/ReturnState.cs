
using UnityEngine;
using System;

public class ReturnState : IState
{
    private GuardAI guard;
    private Action onFinished;
    private int nearestWaypointIndex;

    public ReturnState(GuardAI guardAI, Action finishedCallback)
    {
        guard = guardAI;
        onFinished = finishedCallback;
    }

    public void Enter()
    {
        guard.agent.isStopped = false;
        guard.agent.speed = guard.patrolSpeed;

        if (guard.waypoints == null || guard.waypoints.Length == 0)
        {
            Debug.LogError("[" + guard.name + "] Return: no waypoints assigned");
            onFinished?.Invoke();
            return;
        }

        nearestWaypointIndex = FindNearestWaypoint();

        guard.agent.SetDestination(
            guard.waypoints[nearestWaypointIndex].position
        );

        Debug.Log("[" + guard.name + "] Enter Return: going back to patrol");
    }

    public void Tick()
    {
        if (guard.waypoints == null || guard.waypoints.Length == 0)
            return;

        if (!guard.agent.pathPending &&
            guard.agent.remainingDistance <= guard.agent.stoppingDistance + 0.1f)
        {
            Debug.Log("[" + guard.name + "] Return -> Patrol: back on patrol route");
            onFinished?.Invoke();
        }
    }

    public void Exit()
    {
        Debug.Log("[" + guard.name + "] Exit Return");
    }

    private int FindNearestWaypoint()
    {
        int nearestIndex = 0;
        float shortestDistance = Mathf.Infinity;

        for (int i = 0; i < guard.waypoints.Length; i++)
        {
            if (guard.waypoints[i] == null)
                continue;

            float distance = Vector3.Distance(
                guard.transform.position,
                guard.waypoints[i].position
            );

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }
}
