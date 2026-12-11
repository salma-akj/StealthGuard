
using UnityEngine;
using UnityEngine.InputSystem;

// Attach this script to the PLAYER (the parent object with SpyMovement).
// Press V to switch between first-person and third-person views.

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("Leave empty to use the camera tagged MainCamera.")]
    public Camera cameraToControl;

    [Header("Camera Mode")]
    public bool startInThirdPerson = true;

    [Header("First Person Position")]
    public float firstPersonHeight = 1.6f;
    public float firstPersonForwardOffset = 0.05f;

    [Header("First Person Mouse Look")]
    [Tooltip("Lower value = slower camera rotation.")]
    [Range(0.01f, 0.2f)]
    public float mouseSensitivity = 0.06f;

    [Tooltip("Limits how far up and down the camera can look.")]
    public float minLookAngle = -75f;
    public float maxLookAngle = 75f;

    [Tooltip("Small amount of smoothing. Use 0 for instant mouse response.")]
    [Range(0f, 0.15f)]
    public float firstPersonSmoothTime = 0.04f;

    [Header("Third Person Framing")]
    public float distance = 4f;
    public float pivotHeight = 1.6f;
    public float shoulderOffset = 0f;

    [Range(-10f, 60f)]
    public float pitch = 15f;

    [Header("Third Person Feel")]
    public float followSmoothTime = 0.06f;
    public float rotationSmoothTime = 0.2f;
    public float maxRotationSpeed = 90f;

    [Header("Camera Collision")]
    public LayerMask collisionMask = ~0;
    public float collisionRadius = 0.2f;

    private Camera cam;

    // Third-person camera variables.
    private float yaw;
    private float yawVelocity;
    private Vector3 smoothPivot;
    private Vector3 pivotVelocity;

    // First-person camera variables.
    private bool isFirstPerson;

    private float targetFirstPersonYaw;
    private float targetFirstPersonPitch;

    private float currentFirstPersonYaw;
    private float currentFirstPersonPitch;

    private float firstPersonYawVelocity;
    private float firstPersonPitchVelocity;

    void Start()
    {
        cam = cameraToControl != null
            ? cameraToControl
            : Camera.main;

        if (cam == null)
        {
            Debug.LogError(
                "ThirdPersonCamera: No camera found. " +
                "Assign a camera or use the MainCamera tag."
            );

            enabled = false;
            return;
        }

        CheckForConflicts();

        isFirstPerson = !startInThirdPerson;

        yaw = transform.eulerAngles.y;
        smoothPivot = GetPivot();

        // Initialize first-person rotation.
        targetFirstPersonYaw = transform.eulerAngles.y;
        currentFirstPersonYaw = targetFirstPersonYaw;

        targetFirstPersonPitch = 0f;
        currentFirstPersonPitch = 0f;

        // Lock cursor only in first-person mode.
        SetCursorState();

        if (isFirstPerson)
        {
            UpdateFirstPersonCamera();
        }
        else
        {
            UpdateCamera();
        }

        Debug.Log(
            "ThirdPersonCamera: controlling camera '" +
            cam.name + "' and following '" + name + "'"
        );
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Press V to switch camera mode.
        if (keyboard.vKey.wasPressedThisFrame)
        {
            SwitchCameraMode();
        }

        // Read mouse movement only in first-person mode.
        if (isFirstPerson)
        {
            ReadMouseInput();
        }
    }

    void LateUpdate()
    {
        if (cam == null)
            return;

        if (isFirstPerson)
        {
            UpdateFirstPersonCamera();
        }
        else
        {
            UpdateThirdPersonCamera();
        }
    }

    private void SwitchCameraMode()
    {
        isFirstPerson = !isFirstPerson;

        if (isFirstPerson)
        {
            // Start looking in the direction the player faces.
            targetFirstPersonYaw = transform.eulerAngles.y;
            currentFirstPersonYaw = targetFirstPersonYaw;

            targetFirstPersonPitch = 0f;
            currentFirstPersonPitch = 0f;

            firstPersonYawVelocity = 0f;
            firstPersonPitchVelocity = 0f;

            Debug.Log("Camera switched to FIRST PERSON");
        }
        else
        {
            // Reset third-person camera behind the player.
            yaw = transform.eulerAngles.y;
            yawVelocity = 0f;

            smoothPivot = GetPivot();
            pivotVelocity = Vector3.zero;

            Debug.Log("Camera switched to THIRD PERSON");
        }

        SetCursorState();
    }

    private void SetCursorState()
    {
        if (isFirstPerson)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void ReadMouseInput()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
            return;

        Vector2 mouseDelta = mouse.delta.ReadValue();

        // Horizontal mouse movement: look left and right.
        targetFirstPersonYaw +=
            mouseDelta.x * mouseSensitivity;

        // Vertical mouse movement: look up and down.
        targetFirstPersonPitch -=
            mouseDelta.y * mouseSensitivity;

        // Prevent the camera from flipping upside down.
        targetFirstPersonPitch = Mathf.Clamp(
            targetFirstPersonPitch,
            minLookAngle,
            maxLookAngle
        );
    }

    private void UpdateFirstPersonCamera()
    {
        // Apply light smoothing to horizontal and vertical rotation.
        if (firstPersonSmoothTime > 0f)
        {
            currentFirstPersonYaw = Mathf.SmoothDampAngle(
                currentFirstPersonYaw,
                targetFirstPersonYaw,
                ref firstPersonYawVelocity,
                firstPersonSmoothTime
            );

            currentFirstPersonPitch = Mathf.SmoothDampAngle(
                currentFirstPersonPitch,
                targetFirstPersonPitch,
                ref firstPersonPitchVelocity,
                firstPersonSmoothTime
            );
        }
        else
        {
            // Instant response when smoothing is disabled.
            currentFirstPersonYaw = targetFirstPersonYaw;
            currentFirstPersonPitch = targetFirstPersonPitch;
        }

        // Position the camera at the player's head.
        Vector3 cameraPosition =
            transform.position +
            Vector3.up * firstPersonHeight +
            transform.forward * firstPersonForwardOffset;

        // Rotate the camera without rotating the player.
        Quaternion cameraRotation = Quaternion.Euler(
            currentFirstPersonPitch,
            currentFirstPersonYaw,
            0f
        );

        cam.transform.SetPositionAndRotation(
            cameraPosition,
            cameraRotation
        );
    }

    private void UpdateThirdPersonCamera()
    {
        float maxYawSpeed = maxRotationSpeed > 0f
            ? maxRotationSpeed
            : Mathf.Infinity;

        // Smoothly follow the player's horizontal rotation.
        yaw = Mathf.SmoothDampAngle(
            yaw,
            transform.eulerAngles.y,
            ref yawVelocity,
            rotationSmoothTime,
            maxYawSpeed
        );

        // Smoothly follow the player's position.
        smoothPivot = Vector3.SmoothDamp(
            smoothPivot,
            GetPivot(),
            ref pivotVelocity,
            followSmoothTime
        );

        UpdateCamera();
    }

    private Vector3 GetPivot()
    {
        return transform.position + Vector3.up * pivotHeight;
    }

    private void UpdateCamera()
    {
        Quaternion rotation = Quaternion.Euler(
            pitch,
            yaw,
            0f
        );

        Vector3 desired = smoothPivot +
            rotation * new Vector3(
                shoulderOffset,
                0f,
                -distance
            );

        // Prevent the camera from passing through walls.
        Vector3 direction = desired - smoothPivot;
        float length = direction.magnitude;

        if (length > 0.01f)
        {
            direction /= length;

            if (Physics.SphereCast(
                smoothPivot,
                collisionRadius,
                direction,
                out RaycastHit hit,
                length,
                collisionMask,
                QueryTriggerInteraction.Ignore
            ) && !hit.transform.IsChildOf(transform))
            {
                desired = smoothPivot +
                    direction * Mathf.Max(0.5f, hit.distance);
            }
        }

        cam.transform.SetPositionAndRotation(
            desired,
            rotation
        );
    }

    private void CheckForConflicts()
    {
        Behaviour oldCamera =
            cam.GetComponent("TopDownCamera") as Behaviour;

        if (oldCamera != null && oldCamera.enabled)
        {
            Debug.LogWarning(
                "ThirdPersonCamera: Disabling TopDownCamera."
            );

            oldCamera.enabled = false;
        }

        if (cam.GetComponent("CinemachineBrain") != null)
        {
            Debug.LogWarning(
                "ThirdPersonCamera: CinemachineBrain may override camera position."
            );
        }

        if (cam.GetComponent<Animator>() != null)
        {
            Debug.LogWarning(
                "ThirdPersonCamera: An Animator is attached to the camera."
            );
        }

        if (cam.transform.parent != null)
        {
            Debug.LogWarning(
                "ThirdPersonCamera: Move the camera to the root of the Hierarchy."
            );
        }
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
