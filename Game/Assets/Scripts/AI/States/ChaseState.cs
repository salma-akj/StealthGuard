
using UnityEngine;
using UnityEngine.AI;
using System;

public class ChaseState : IState
{
    private GuardAI guard;
    private Action onLostSight;
    private Action onCaught;
    private float repathTimer;

    public ChaseState(GuardAI guardAI, Action lostSightCallback, Action caughtCallback)
    {
        guard = guardAI;
        onLostSight = lostSightCallback;
        onCaught = caughtCallback;
    }

    public void Enter()
    {
        repathTimer = 0f;
        guard.agent.isStopped = false;
        guard.agent.speed = guard.chaseSpeed;

        Debug.Log("[" + guard.name + "] Enter Chase: pursuing the player");
    }

    public void Tick()
    {
        if (guard.visionSensor == null)
            return;

        if (guard.visionSensor.CanSeeNow)
            guard.lastKnownPosition = guard.visionSensor.LastSeenPosition;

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

        if (!guard.visionSensor.Spotted)
        {
            Debug.Log("[" + guard.name + "] Chase -> Search: lost sight of the player");
            onLostSight?.Invoke();
        }
    }

    public void Exit()
    {
        Debug.Log("[" + guard.name + "] Exit Chase");
    }
}
