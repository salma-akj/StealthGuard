
using UnityEngine;
using UnityEngine.AI;
using System;

public class GuardAI : MonoBehaviour
{
    [Header("Components")]
    public NavMeshAgent agent;
    public VisionSensor visionSensor;
    public HearingSensor hearingSensor;
    public Animator animator;

    [Header("Patrol")]
    public Transform[] waypoints;
    public float patrolSpeed = 1.2f;
    public float waitTime = 2f;
    public float lookAroundAngle = 50f;

    [Header("Movement Speeds")]
    public float investigateSpeed = 1.8f;
    public float chaseSpeed = 2.6f;

    [Header("State Settings")]
    public float catchDistance = 1f;
    public float suspiciousDuration = 2.5f;
    public float searchDuration = 10f;
    public int searchPointCount = 3;
    public float searchRadius = 4f;
    public float searchPointWait = 2f;
    public float turnSpeed = 180f;

    [Header("Player Information")]
    public Vector3 lastKnownPosition;

    private GuardStateMachine stateMachine;
    private IState currentState;
    private bool playerCaught;

    // Active IState-based guards, read by the existing GameHUD.
    public static readonly System.Collections.Generic.List<GuardAI> All =
        new System.Collections.Generic.List<GuardAI>();

    public int AlertLevel
    {
        get
        {
            if (currentState is ChaseState) return 3;
            if (currentState is SearchState) return 2;
            if (currentState is SuspiciousState) return 1;
            return 0;
        }
    }

    public static event Action PlayerCaught;

    private void Awake()
    {
        // Find components automatically if not assigned
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (agent == null)
            agent = GetComponentInChildren<NavMeshAgent>();

        if (visionSensor == null)
            visionSensor = GetComponent<VisionSensor>();

        if (visionSensor == null)
            visionSensor = GetComponentInChildren<VisionSensor>();

        if (hearingSensor == null)
            hearingSensor = GetComponent<HearingSensor>();

        if (hearingSensor == null)
            hearingSensor = GetComponentInChildren<HearingSensor>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
            animator.applyRootMotion = false;

        stateMachine = new GuardStateMachine();
    }

    private void OnEnable()
    {
        if (!All.Contains(this))
            All.Add(this);

        if (hearingSensor != null)
            hearingSensor.NoiseHeard += OnNoiseHeard;

        AlertManager.Alerted += OnAlertReceived;
    }

    private void OnDisable()
    {
        All.Remove(this);

        if (hearingSensor != null)
            hearingSensor.NoiseHeard -= OnNoiseHeard;

        AlertManager.Alerted -= OnAlertReceived;
    }

    private void Start()
    {
        if (agent == null)
        {
            Debug.LogError("[" + name + "] NavMeshAgent is missing!");
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("[" + name + "] Guard is not on the NavMesh!");
            enabled = false;
            return;
        }

        if (animator == null)
        {
            Debug.LogWarning("[" + name + "] Animator is missing!");
        }

        ChangeState(new PatrolState(this), "starting patrol");
    }

    private void Update()
    {
        if (playerCaught || currentState == null)
            return;

        // Visual detection has priority over other states
        if (!(currentState is ChaseState) &&
            visionSensor != null &&
            (visionSensor.Spotted || visionSensor.CanSeeNow))
        {
            lastKnownPosition = visionSensor.LastSeenPosition;

            float distance = Vector3.Distance(
                transform.position,
                visionSensor.TargetPosition
            );

            ChangeState(
                new ChaseState(this, OnLostPlayer, CatchPlayer),
                "saw player at " + distance.ToString("F1") + " m"
            );

            if (AlertManager.Instance != null)
            {
                AlertManager.Instance.RaiseAlert(
                    lastKnownPosition,
                    this
                );
            }
        }

        stateMachine.Tick();

        // Update animation after state processing
        UpdateAnimator();
    }

    private void UpdateAnimator()
    {
        if (animator == null || agent == null)
            return;

        // Send movement speed to Animator
        float speed = agent.velocity.magnitude;

        animator.SetFloat(
            "Speed",
            speed,
            0.1f,
            Time.deltaTime
        );

        // Send current state to Animator
        animator.SetBool(
            "IsSuspicious",
            currentState is SuspiciousState
        );

        animator.SetBool(
            "IsInvestigating",
            (currentState is SearchState ||
            currentState is ReturnState) && 
            agent.velocity.magnitude < 0.1f
        );
    }

    private void ChangeState(IState newState, string reason)
    {
        if (newState == null || currentState == newState)
            return;

        string oldState = currentState == null
            ? "None"
            : currentState.GetType().Name.Replace("State", "");

        string newStateName = newState.GetType().Name.Replace("State", "");

        currentState = newState;

        stateMachine.ChangeState(newState);

        Debug.Log(
            "[" + name + "] " +
            oldState + " -> " +
            newStateName + ": " +
            reason
        );
    }

    private void OnNoiseHeard(Vector3 position, float distance)
{
    if (playerCaught ||
        currentState is ChaseState ||
        currentState is SuspiciousState ||
        currentState is SearchState ||
        currentState is ReturnState)
    {
        return;
    }

    ChangeState(
        new SuspiciousState(this, position, OnSuspiciousFinished),
        "heard a noise " + distance.ToString("F1") + " m away"
    );
}

    private void OnSuspiciousFinished(Vector3 position)
    {
        lastKnownPosition = position;

        ChangeState(
            new SearchState(this, OnSearchFinished),
            "checking the noise location"
        );
    }

    private void OnLostPlayer()
    {
        ChangeState(
            new SearchState(this, OnSearchFinished),
            "lost sight of the player"
        );
    }

    private void OnSearchFinished()
    {
        ChangeState(
            new ReturnState(this, OnReturnFinished),
            "search finished"
        );
    }

    private void OnReturnFinished()
    {
        ChangeState(
            new PatrolState(this),
            "back on patrol route"
        );
    }

    private void OnAlertReceived(Vector3 position, Component source)
    {
        if (playerCaught ||
            source == this ||
            currentState is ChaseState ||
            currentState is ReturnState)
            return;

        // An alert near the current search location must not restart that search.
        if (currentState is SearchState &&
            Vector3.Distance(position, lastKnownPosition) < searchRadius)
            return;

        // Do not interrupt a visual detection
        if (visionSensor != null &&
            (visionSensor.Spotted || visionSensor.CanSeeNow))
            return;

        lastKnownPosition = position;

        ChangeState(
            new SearchState(this, OnSearchFinished),
            "alert received from " + source.name
        );
    }

    private void CatchPlayer()
    {
        if (playerCaught)
            return;

        playerCaught = true;
        agent.isStopped = true;

        Debug.Log("[" + name + "] Player caught!");

        PlayerCaught?.Invoke();
    }
}
