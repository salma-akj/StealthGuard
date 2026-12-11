using UnityEngine;

// Put on the PLAYER. Footsteps make noise: quieter when crouching, louder when running.
// Anything else (a thrown bottle...) can call NoiseEmitter.Emit(position, radius, reason).
[RequireComponent(typeof(PlayerStealth))]
public class NoiseEmitter : MonoBehaviour
{
    // Noise(position, radius): every HearingSensor listens to this event.
    public static event System.Action<Vector3, float> Noise;

    private static Vector3 lastNoisePosition;
    private static float lastNoiseRadius;
    private static float lastNoiseTime = -999f;

    public static void Emit(Vector3 position, float radius, string reason = "noise", bool log = true)
    {
        lastNoisePosition = position;
        lastNoiseRadius = radius;
        lastNoiseTime = Time.time;

        if (log)
            Debug.Log("Noise: " + reason + " at " + position.ToString("F1") + ", radius " + radius.ToString("F1") + " m");

        Noise?.Invoke(position, radius);
    }

    [Header("Footstep radius (m)")]
    public float crouchRadius = 1.5f;
    public float walkRadius = 4f;
    public float runRadius = 9f;

    [Header("Seconds between two footsteps")]
    public float crouchInterval = 0.8f;
    public float walkInterval = 0.55f;
    public float runInterval = 0.35f;

    [Header("Debug")]
    public bool logFootsteps = false;

    private PlayerStealth stealth;
    private float stepTimer;

    void Awake()
    {
        stealth = GetComponent<PlayerStealth>();
    }

    void Update()
    {
        if (!stealth.IsMoving)
        {
            stepTimer = 0f;   // the next step is heard right away when he starts moving
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        float radius, interval;
        string kind;
        if (stealth.IsCrouching)    { radius = crouchRadius; interval = crouchInterval; kind = "crouch footstep"; }
        else if (stealth.IsRunning) { radius = runRadius;    interval = runInterval;    kind = "running footstep"; }
        else                        { radius = walkRadius;   interval = walkInterval;   kind = "walking footstep"; }

        Emit(transform.position, radius, kind, logFootsteps);
        stepTimer = interval;
    }

    // Shows the last noise as a sphere for one second (Scene and Game view with Gizmos on)
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || Time.time - lastNoiseTime > 1f) return;
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 1f);
        Gizmos.DrawWireSphere(lastNoisePosition, lastNoiseRadius);
    }
}