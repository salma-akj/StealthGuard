using UnityEngine;

// Put on the PLAYER. This is the ONE place where "a step was taken" is decided.
//   -> NoiseEmitter.Noise (static event)   : listened to by every guard's HearingSensor (the AI hears it)
//   -> FootstepTaken (instance event)      : listened to by FootstepSounds (the player hears it)
// Anything else (a thrown bottle...) can call NoiseEmitter.Emit(position, radius, reason).
[RequireComponent(typeof(PlayerStealth))]
public class NoiseEmitter : MonoBehaviour
{
    public enum StepKind { Crouch, Walk, Run }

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

    // Raised on every footstep (kind of step, noise radius) - used for the footstep audio
    public event System.Action<StepKind, float> FootstepTaken;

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

        StepKind kind;
        float radius, interval;
        if (stealth.IsCrouching)    { kind = StepKind.Crouch; radius = crouchRadius; interval = crouchInterval; }
        else if (stealth.IsRunning) { kind = StepKind.Run;    radius = runRadius;    interval = runInterval; }
        else                        { kind = StepKind.Walk;   radius = walkRadius;   interval = walkInterval; }

        FootstepTaken?.Invoke(kind, radius);                                  // audio
        Emit(transform.position, radius, kind + " footstep", logFootsteps);   // AI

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