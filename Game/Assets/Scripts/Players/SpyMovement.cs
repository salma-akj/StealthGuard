using UnityEngine;
using UnityEngine.InputSystem;

// Uses the NEW Input System (Keyboard.current).
// Keys are read by physical position: WASD on QWERTY = ZQSD on AZERTY. Arrow keys work everywhere.
[RequireComponent(typeof(CharacterController))]
public class SpyMovement : MonoBehaviour
{
    [Header("Speeds")]
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float crouchSpeed = 1f;
    public float rotationSpeed = 10f;
    public float gravity = -9.81f;

    [Header("References")]
    [Tooltip("Leave empty to use the Main Camera (needs the MainCamera tag)")]
    public Transform cameraTransform;

    private CharacterController controller;
    private Animator animator;
    private float verticalVelocity;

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
        float speed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);

        // --- Rotation ---
        if (isMoving)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // --- Gravity ---
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // --- One single Move call ---
        Vector3 velocity = move * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // --- Animations ---
        if (animator != null)
        {
            float animSpeed = isMoving ? (isRunning ? 3f : 1f) : 0f;
            animator.SetFloat(SpeedHash, animSpeed, 0.1f, Time.deltaTime);
            animator.SetBool(CrouchHash, isCrouching);
        }
    }
}