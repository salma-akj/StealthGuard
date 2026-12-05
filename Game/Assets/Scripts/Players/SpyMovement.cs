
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
    Debug.Log("SpyMovement: Start() executed!");

    animator = GetComponentInChildren<Animator>();
    controller = GetComponent<CharacterController>();

    if (controller == null)
    {
        Debug.LogError("SpyMovement ERROR: CharacterController is missing!");
        enabled = false;
        return;
    }

    if (animator == null)
    {
        Debug.LogError("SpyMovement ERROR: Animator is missing!");
        enabled = false;
        return;
    }

    Debug.Log("SpyMovement: CharacterController found!");
    Debug.Log("SpyMovement: Animator found!");
    Debug.Log("SpyMovement: Initialization successful!");
}

    void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
// Diagnostic: check whether Unity receives the W key
if (Input.GetKeyDown(KeyCode.W))
{
    Debug.Log("KEYBOARD TEST: W key detected!");
}

// Diagnostic: display the actual axis values
if (Input.GetKeyDown(KeyCode.W) ||
    Input.GetKeyDown(KeyCode.A) ||
    Input.GetKeyDown(KeyCode.S) ||
    Input.GetKeyDown(KeyCode.D))
{
    Debug.Log(
        "AXIS TEST: Horizontal = " + horizontal +
        ", Vertical = " + vertical
    );
}


        if (Mathf.Abs(horizontal) > 0.01f ||
        Mathf.Abs(vertical) > 0.01f)
{
    Debug.Log(
        "Input detected! Horizontal: " + horizontal +
        " | Vertical: " + vertical
    );
}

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
        if (isMoving)
{
    Debug.Log("SpyMovement: Moving at speed " + speed);
}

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
