using UnityEngine;
using UnityEngine.InputSystem;

// Put on the PLAYER (parent object with SpyMovement).
// Tells the guards' senses how "visible" and how "loud" the Spy is right now.
public class PlayerStealth : MonoBehaviour
{
    [Header("Point the guards aim at (height above the feet)")]
    public float standingHeight = 1.1f;
    public float crouchingHeight = 0.6f;

    [Tooltip("Above this horizontal speed (m/s) the Spy counts as running")]
    public float runSpeedThreshold = 2.6f;

    public bool IsCrouching { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsMoving { get; private set; }
    public float Speed { get; private set; }

    // The point the guard's vision ray aims at (chest when standing, lower when crouching)
    public Vector3 TargetPoint =>
        transform.position + Vector3.up * (IsCrouching ? crouchingHeight : standingHeight);

    private Vector3 lastPosition;

    void Start()
    {
        lastPosition = transform.position;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        IsCrouching = kb != null && kb.leftCtrlKey.isPressed;

        // Real horizontal speed, measured from the position (works with any movement script)
        Vector3 delta = transform.position - lastPosition;
        delta.y = 0f;
        Speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        lastPosition = transform.position;

        IsMoving = Speed > 0.2f;
        IsRunning = IsMoving && !IsCrouching && Speed >= runSpeedThreshold;
    }
}