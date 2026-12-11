using UnityEngine;

// Put on each GUARD. The player is seen if he is:
//   - closer than View Distance (12 m),
//   - within View Angle (50 degrees) of the guard's forward direction,
//   - and the ray from the eyes to the player is not blocked by anything.
// Anti-flicker: awareness fills in "Detection Time" and drains in "Forget Time",
// and once the player is spotted the cone is a little wider (margins), so the state never flickers.
public class VisionSensor : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Leave empty: finds the object tagged Player that has PlayerStealth")]
    public Transform target;

    [Header("Vision cone")]
    public float viewDistance = 12f;
    [Range(1f, 180f)] public float viewAngle = 50f;      // degrees on each side of the forward direction
    [Tooltip("The eyes (the VisionPoint child). Empty = 1.6 m above the guard's feet")]
    public Transform eyes;
    [Tooltip("Layers that can block the view (walls, furniture). Everything works to start with")]
    public LayerMask obstacleMask = ~0;

    [Header("Anti-flicker")]
    [Tooltip("Seconds of continuous sight before the player counts as spotted")]
    public float detectionTime = 0.4f;
    [Tooltip("Seconds to forget the player after losing sight")]
    public float forgetTime = 1.5f;
    [Tooltip("Once spotted, the cone is this much longer (m)...")]
    public float rangeMargin = 1.5f;
    [Tooltip("...and this much wider (degrees)")]
    public float angleMargin = 10f;

    [Header("Debug")]
    public bool drawGizmos = true;

    public bool CanSeeNow { get; private set; }       // instant result of the cone + ray test
    public bool Spotted { get; private set; }         // stable result used by the state machine
    public float Awareness { get; private set; }      // 0..1
    public float DistanceToTarget { get; private set; }
    public Vector3 LastSeenPosition { get; private set; }
    public Vector3 TargetPosition => target != null ? target.position : transform.position;

    private PlayerStealth stealth;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    private Vector3 EyePosition => eyes != null ? eyes.position : transform.position + Vector3.up * 1.6f;

    void Start()
    {
        if (eyes == null)
        {
            Transform visionPoint = transform.Find("VisionPoint");
            if (visionPoint != null) eyes = visionPoint;
        }
    }

    void Update()
    {
        if (target == null)
        {
            ResolveTarget();
            if (target == null) return;
        }
        if (stealth == null) stealth = target.GetComponent<PlayerStealth>();

        CanSeeNow = Check(Spotted);

        if (CanSeeNow)
        {
            LastSeenPosition = target.position;
            Awareness += Time.deltaTime / Mathf.Max(0.01f, detectionTime);
        }
        else
        {
            Awareness -= Time.deltaTime / Mathf.Max(0.01f, forgetTime);
        }
        Awareness = Mathf.Clamp01(Awareness);

        // Hysteresis: spotted at 1, forgotten only below 0.5
        if (!Spotted && Awareness >= 1f) Spotted = true;
        else if (Spotted && Awareness <= 0.5f) Spotted = false;
    }

    public void ResetAwareness()
    {
        Awareness = 0f;
        Spotted = false;
        CanSeeNow = false;
    }

    private bool Check(bool alreadyAware)
    {
        Vector3 origin = EyePosition;
        Vector3 point = stealth != null ? stealth.TargetPoint : target.position + Vector3.up * 1.1f;
        Vector3 toTarget = point - origin;
        float distance = toTarget.magnitude;
        DistanceToTarget = distance;

        if (distance < 0.01f) return true;

        // 1. Range
        if (distance > viewDistance + (alreadyAware ? rangeMargin : 0f)) return false;

        // 2. Angle (measured on the floor plane, from the guard's forward direction)
        Vector3 flat = toTarget;
        flat.y = 0f;
        float angleLimit = viewAngle + (alreadyAware ? angleMargin : 0f);
        if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > angleLimit) return false;

        // 3. Line of sight: anything between the eyes and the player blocks the view
        Vector3 direction = toTarget / distance;
        int count = Physics.RaycastNonAlloc(origin, direction, hits, distance, obstacleMask,
                                            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform hitTransform = hits[i].transform;
            if (hitTransform.IsChildOf(target)) continue;      // the player himself
            if (hitTransform.IsChildOf(transform)) continue;   // the guard himself
            return false;                                      // a wall, a cabinet...
        }

        return true;
    }

    private void ResolveTarget()
    {
        GameObject[] tagged = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject go in tagged)
        {
            PlayerStealth ps = go.GetComponent<PlayerStealth>();
            if (ps != null)
            {
                target = go.transform;
                stealth = ps;
                return;
            }
        }

        if (tagged.Length > 0)
            target = tagged[0].transform;
    }

    // Vision cone drawn with Gizmos (turn Gizmos on in the Game view to see it while playing)
    void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        Vector3 origin = EyePosition;
        Gizmos.color = Spotted ? Color.red : (Awareness > 0f ? new Color(1f, 0.5f, 0f) : Color.yellow);

        Vector3 forward = transform.forward;
        Vector3 left = Quaternion.AngleAxis(-viewAngle, Vector3.up) * forward * viewDistance;
        Vector3 right = Quaternion.AngleAxis(viewAngle, Vector3.up) * forward * viewDistance;

        Gizmos.DrawLine(origin, origin + left);
        Gizmos.DrawLine(origin, origin + right);

        const int segments = 24;
        Vector3 previous = origin + left;
        for (int i = 1; i <= segments; i++)
        {
            float a = Mathf.Lerp(-viewAngle, viewAngle, i / (float)segments);
            Vector3 next = origin + Quaternion.AngleAxis(a, Vector3.up) * forward * viewDistance;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }

        if (Application.isPlaying && CanSeeNow && target != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(origin, stealth != null ? stealth.TargetPoint : target.position);
        }
    }
}