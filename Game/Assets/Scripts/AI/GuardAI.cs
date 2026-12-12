
using UnityEngine;
using UnityEngine.AI;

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

    [Header("Movement Speeds")]
    public float investigateSpeed = 1.8f;
    public float chaseSpeed = 2.6f;

    [Header("State Settings")]
    public float catchDistance = 1f;
    public float waitTime = 2.5f;
    public float suspiciousDuration = 2.5f;
    public float searchDuration = 10f;
    public int searchPointCount = 3;
    public float searchRadius = 4f;
    public float searchPointWait = 2f;

    [Header("Player Information")]
    public Vector3 lastKnownPosition;

    private GuardStateMachine stateMachine;

    private void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (visionSensor == null)
            visionSensor = GetComponent<VisionSensor>();

        if (hearingSensor == null)
            hearingSensor = GetComponent<HearingSensor>();

        if (animator == null)
            animator = GetComponent<Animator>();

        stateMachine = new GuardStateMachine();
    }

    private void Update()
    {
        if (stateMachine != null)
            stateMachine.Tick();
    }
}
