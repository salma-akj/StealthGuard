
using UnityEngine;
using System;

public class SuspiciousState : IState
{
    private GuardAI guard;
    private Vector3 noisePosition;
    private Action<Vector3> onFinished;

    private float stateTimer;

    public SuspiciousState(
        GuardAI guardAI,
        Vector3 position,
        Action<Vector3> finishedCallback)
    {
        guard = guardAI;
        noisePosition = position;
        onFinished = finishedCallback;
    }

    public void Enter()
    {
        stateTimer = 0f;

        guard.agent.isStopped = true;

        Debug.Log("[" + guard.name + "] Enter Suspicious: heard a noise");
    }

    public void Tick()
    {
        stateTimer += Time.deltaTime;

        // Turn toward the noise
        Vector3 direction = noisePosition - guard.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            guard.transform.rotation = Quaternion.RotateTowards(
                guard.transform.rotation,
                targetRotation,
                guard.turnSpeed * Time.deltaTime
            );
        }

        // After the suspicious duration, investigate the noise
        if (stateTimer >= guard.suspiciousDuration)
        {
            guard.lastKnownPosition = noisePosition;

            Debug.Log("[" + guard.name + "] Suspicious -> Search: checking the noise");

            onFinished?.Invoke(noisePosition);
        }
    }

    public void Exit()
    {
        guard.agent.isStopped = false;

        Debug.Log("[" + guard.name + "] Exit Suspicious");
    }
}
