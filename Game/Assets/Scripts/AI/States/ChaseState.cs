
using UnityEngine;
using UnityEngine.AI;
using System;

public class ChaseState : IState
{
    private GuardAI guard;
    private Action onLostSight;
    private Action onCaught;
    private float repathTimer;
    private bool lostSight;

    public ChaseState(GuardAI guardAI, Action lostSightCallback, Action caughtCallback)
    {
        guard = guardAI;
        onLostSight = lostSightCallback;
        onCaught = caughtCallback;
    }

    public void Enter()
    {
        repathTimer = 0f;
        lostSight = false;
        guard.agent.isStopped = false;
        guard.agent.speed = guard.chaseSpeed;

        Debug.Log("[" + guard.name + "] Enter Chase: pursuing the player");
    }

    public void Tick()
    {
        if (guard.visionSensor == null)
            return;

        if (guard.visionSensor.CanSeeNow)
        {
            guard.lastKnownPosition = guard.visionSensor.LastSeenPosition;
            lostSight = false;
        }
        else if (!guard.visionSensor.Spotted)
        {
            lostSight = true;
        }

        repathTimer -= Time.deltaTime;

        if (repathTimer <= 0f)
        {
            repathTimer = 0.15f;

            if (NavMesh.SamplePosition(
                guard.lastKnownPosition,
                out NavMeshHit hit,
                3f,
                NavMesh.AllAreas))
            {
                guard.agent.SetDestination(hit.position);
            }
        }

        Vector3 delta = guard.visionSensor.TargetPosition - guard.transform.position;
        delta.y = 0f;

        if (guard.visionSensor.CanSeeNow &&
            delta.magnitude <= guard.catchDistance)
        {
            Debug.Log("[" + guard.name + "] Caught the player!");
            onCaught?.Invoke();
            return;
        }

        if (lostSight && !guard.visionSensor.CanSeeNow && HasReachedLastKnownPosition())
        {
            Debug.Log("[" + guard.name + "] Chase -> Search: reached the last known position");
            onLostSight?.Invoke();
        }
    }

    private bool HasReachedLastKnownPosition()
    {
        if (guard.agent.pathPending)
            return false;

        // An invalid or partial path that has stopped moving cannot make further progress.
        bool movementImpossible = guard.agent.pathStatus != NavMeshPathStatus.PathComplete &&
                                  guard.agent.velocity.sqrMagnitude < 0.01f;

        bool reachedDestination = guard.agent.hasPath &&
                                  guard.agent.remainingDistance <= guard.agent.stoppingDistance + 0.1f;

        // A completed path can be cleared by the agent on arrival.
        bool arrivedWithoutPath = !guard.agent.hasPath &&
                                  Vector3.Distance(guard.transform.position, guard.lastKnownPosition) <=
                                  guard.agent.stoppingDistance + 0.2f;

        return movementImpossible || reachedDestination || arrivedWithoutPath;
    }

    public void Exit()
    {
        Debug.Log("[" + guard.name + "] Exit Chase");
    }
}
