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
    private int pointLimit;
    private float durationLimit;

    public SearchState(GuardAI guardAI, Action finishedCallback)
    {
        guard = guardAI;
        onFinished = finishedCallback;
    }

    public void Enter()
    {
        searchTimer = 0f;
        durationLimit = Mathf.Clamp(guard.searchDuration, 0f, 10f);
        pointLimit = Mathf.Clamp(guard.searchPointCount, 1, 3);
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

        if (searchTimer >= durationLimit)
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

        if (guard.HasArrived())
        {
            guard.agent.ResetPath();

            isWaiting = true;
            waitTimer = 0f;
        }
    }

    private void SetNextSearchPoint()
    {
        // Keep visiting new random points (3 per round) until the search timer ends:
        // the guard searches for the whole duration (10 s), then returns to patrol.
        if (pointsVisited >= pointLimit)
            pointsVisited = 0;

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
            // Keep the three-point search flow even if sampling fails; the last known
            // position is still a valid fallback location to investigate.
            guard.agent.isStopped = false;
            guard.agent.SetDestination(guard.lastKnownPosition);

            Debug.Log("[" + guard.name + "] Search point " +
                      pointsVisited + ": fallback to last known position");
        }
    }

    private void FinishSearch()
    {
        if (hasFinished)
            return;

        hasFinished = true;
        guard.agent.ResetPath();

        Debug.Log("[" + guard.name + "] Search finished after " 
          + searchTimer.ToString("F1") 
          + " seconds. Returning to Patrol.");

        onFinished?.Invoke();
    }

    public void Exit()
    {
        guard.agent.isStopped = false;

        Debug.Log("[" + guard.name + "] Exit Search");
    }
}