
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SpyMovement : MonoBehaviour
{
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float crouchSpeed = 1f;
    public float gravity = -9.81f;
    public float rotationSpeed = 10f;

    private Animator animator;
    private CharacterController controller;
    private float verticalVelocity;

void Start()
{
    animator = GetComponentInChildren<Animator>();
    controller = GetComponent<CharacterController>();

    if (animator == null)
    {
        Debug.LogError("SpyMovement: No Animator found!");
        enabled = false;
        return;
    }
}

    void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 movement = new Vector3(horizontal, 0f, vertical).normalized;

        bool isMoving = movement.magnitude > 0.01f;
        bool isRunning = Input.GetKey(KeyCode.LeftShift)
                      || Input.GetKey(KeyCode.RightShift);
        bool isCrouching = Input.GetKey(KeyCode.LeftControl);

        float speed = isCrouching ? crouchSpeed :
                      isRunning ? runSpeed : walkSpeed;

        // Rotation du Spy
        if (isMoving)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // Déplacement
        controller.Move(movement * speed * Time.deltaTime);

        // Gravité
        if (controller.isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        // Animations
        animator.SetFloat("Speed", isMoving ? (isRunning ? 3f : 1f) : 0f);
        animator.SetBool("IsCrouching", isCrouching);
    }
}
