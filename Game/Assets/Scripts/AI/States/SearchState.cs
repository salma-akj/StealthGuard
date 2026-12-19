
using UnityEngine;
using UnityEngine.AI;
using System;

public class SearchState : IState
{
    private GuardAI guard;
    private Action onFinished;

    private float searchTimer;
    private float waitTimer;
    private int pointsVisited;
    private bool isWaiting;
    private bool hasFinished;

    public SearchState(GuardAI guardAI, Action finishedCallback)
    {
        guard = guardAI;
        onFinished = finishedCallback;
    }

    public void Enter()
    {
        searchTimer = 0f;
        waitTimer = 0f;
        pointsVisited = 0;
        isWaiting = false;
        hasFinished = false;

        guard.agent.isStopped = false;
        guard.agent.speed = guard.investigateSpeed;

        Debug.Log("[" + guard.name + "] Enter Search: looking for the player");

        SetNextSearchPoint();
    }

    public void Tick()
    {
        if (hasFinished)
            return;

        searchTimer += Time.deltaTime;

        if (searchTimer >= guard.searchDuration)
        {
            FinishSearch();
            return;
        }

        if (isWaiting)
        {
            waitTimer += Time.deltaTime;

            if (waitTimer >= guard.searchPointWait)
            {
                isWaiting = false;
                SetNextSearchPoint();
            }

            return;
        }

        if (!guard.agent.pathPending &&
            guard.agent.hasPath &&
            guard.agent.remainingDistance <= guard.agent.stoppingDistance + 0.1f)
        {
            guard.agent.ResetPath();

            isWaiting = true;
            waitTimer = 0f;
        }
    }

    private void SetNextSearchPoint()
    {
        if (pointsVisited >= guard.searchPointCount)
        {
            FinishSearch();
            return;
        }

        pointsVisited++;

        Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * guard.searchRadius;

        Vector3 randomPoint = guard.lastKnownPosition +
            new Vector3(randomCircle.x, 0f, randomCircle.y);

        if (NavMesh.SamplePosition(
            randomPoint,
            out NavMeshHit hit,
            3f,
            NavMesh.AllAreas))
        {
            guard.agent.isStopped = false;
            guard.agent.SetDestination(hit.position);

            Debug.Log("[" + guard.name + "] Search point " +
                      pointsVisited + ": " + hit.position);
        }
        else
        {
            Debug.LogWarning("[" + guard.name + "] Search point not found on NavMesh.");
            FinishSearch();
        }
    }

    private void FinishSearch()
    {
        if (hasFinished)
            return;

        hasFinished = true;
        guard.agent.ResetPath();

        Debug.Log("[" + guard.name + "] Search -> Return: search completed");

        onFinished?.Invoke();
    }

    public void Exit()
    {
        guard.agent.isStopped = false;

        Debug.Log("[" + guard.name + "] Exit Search");
    }
}
