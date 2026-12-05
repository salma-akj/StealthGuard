using UnityEngine;
using UnityEngine.InputSystem;

// Uses the NEW Input System (Keyboard.current).
// Keys are read by physical position: WASD on QWERTY = ZQSD on AZERTY. Arrow keys work everywhere.
[RequireComponent(typeof(CharacterController))]
public class SpyMovement : MonoBehaviour
{
    [Header("Speeds")]
    public float walkSpeed = 1.6f;
    public float runSpeed = 3.5f;
    public float crouchSpeed = 1f;

    [Header("Feel")]
    public float rotationSpeed = 12f;
    [Tooltip("How fast the Spy reaches full speed (m/s²). Lower = slower start, hides animation blend.")]
    public float acceleration = 10f;
    public float deceleration = 14f;
    public float gravity = -9.81f;

    [Header("References")]
    [Tooltip("Leave empty to use the Main Camera (needs the MainCamera tag)")]
    public Transform cameraTransform;

    private CharacterController controller;
    private Animator animator;
    private float verticalVelocity;
    private float currentSpeed;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int CrouchHash = Animator.StringToHash("IsCrouching");

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        // CharacterController.Move already moves the player: root motion would fight it
        if (animator != null)
            animator.applyRootMotion = false;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // --- Input ---
        float x = 0f;
        float z = 0f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  x -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    z += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  z -= 1f;

        Vector3 input = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);

        bool isCrouching = kb.leftCtrlKey.isPressed;
        bool isRunning = !isCrouching &&
                         (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

        // --- Camera-relative direction ---
        Vector3 move = input;
        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            move = forward * input.z + right * input.x;
        }

        bool isMoving = move.sqrMagnitude > 0.01f;

        // --- Target speed + rotation ---
        float targetSpeed = 0f;
        if (isMoving)
        {
            targetSpeed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);

            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

            // Move slower while still turning, so the Spy doesn't slide sideways
            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, move.normalized));
            targetSpeed *= Mathf.Lerp(0.2f, 1f, alignment);
        }

        // --- Smooth acceleration (matches the animation blend) ---
        float rate = targetSpeed > currentSpeed ? acceleration : deceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.deltaTime);

        // --- Gravity ---
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // --- One single Move call, always along the facing direction ---
        Vector3 velocity = transform.forward * currentSpeed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // --- Animations: the Animator receives the REAL speed (m/s) ---
        // so the animation always matches the actual movement.
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, currentSpeed, 0.05f, Time.deltaTime);
            animator.SetBool(CrouchHash, isCrouching);
        }
    }
}