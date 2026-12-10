using UnityEngine;

// Put this script on the PLAYER (the parent object that has SpyMovement), NOT on the camera.
// The camera is LOCKED behind the player's back: when the player turns, the whole view turns with him.
// No mouse look.
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("Optional. Leave empty to use the camera tagged MainCamera")]
    public Camera cameraToControl;

    [Header("Framing")]
    public float distance = 4f;          // how far behind the player
    public float pivotHeight = 1.6f;     // the camera looks at this point (about the head)
    public float shoulderOffset = 0f;    // 0 = exactly behind the back, 0.4 = slightly over the right shoulder
    [Range(-10f, 60f)] public float pitch = 15f;   // looking down angle: 0 = level, 60 = almost top-down

    [Header("Feel")]
    public float followSmoothTime = 0.06f;      // position smoothing
    [Tooltip("0 = rigidly locked behind the player. 0.1-0.3 = soft turn")]
    public float rotationSmoothTime = 0.2f;
    [Tooltip("Maximum degrees per second the camera may rotate. Lower = calmer camera. 0 = no limit")]
    public float maxRotationSpeed = 90f;

    [Header("Walls")]
    [Tooltip("The camera is pulled closer when a wall or furniture is between it and the player")]
    public LayerMask collisionMask = ~0;
    public float collisionRadius = 0.2f;

    private Camera cam;
    private float yaw;
    private float yawVelocity;
    private Vector3 smoothPivot;
    private Vector3 pivotVelocity;

    void Start()
    {
        cam = cameraToControl != null ? cameraToControl : Camera.main;

        if (cam == null)
        {
            Debug.LogError("ThirdPersonCamera: no camera found. Give your camera the 'MainCamera' tag.");
            enabled = false;
            return;
        }

        CheckForConflicts();

        yaw = transform.eulerAngles.y;     // start exactly behind the player
        smoothPivot = GetPivot();

        Debug.Log("ThirdPersonCamera: controlling camera '" + cam.name +
                  "' and following '" + name + "'");

        UpdateCamera();
    }

    void LateUpdate()
    {
        if (cam == null) return;

        // The camera yaw follows the player's yaw: it always stays behind his back
        float maxYawSpeed = maxRotationSpeed > 0f ? maxRotationSpeed : Mathf.Infinity;
        yaw = Mathf.SmoothDampAngle(yaw, transform.eulerAngles.y, ref yawVelocity, rotationSmoothTime, maxYawSpeed);
        smoothPivot = Vector3.SmoothDamp(smoothPivot, GetPivot(), ref pivotVelocity, followSmoothTime);

        UpdateCamera();
    }

    private Vector3 GetPivot()
    {
        return transform.position + Vector3.up * pivotHeight;
    }

    private void UpdateCamera()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = smoothPivot + rotation * new Vector3(shoulderOffset, 0f, -distance);

        // Keep the camera in front of walls / furniture
        Vector3 direction = desired - smoothPivot;
        float length = direction.magnitude;
        if (length > 0.01f)
        {
            direction /= length;
            if (Physics.SphereCast(smoothPivot, collisionRadius, direction, out RaycastHit hit, length,
                                   collisionMask, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(transform))
            {
                desired = smoothPivot + direction * Mathf.Max(0.5f, hit.distance);
            }
        }

        cam.transform.SetPositionAndRotation(desired, rotation);
    }

    // The usual reasons for "the camera stays in place"
    private void CheckForConflicts()
    {
        Camera[] all = Camera.allCameras;
        if (all.Length > 1)
        {
            string names = "";
            foreach (Camera c in all) names += "'" + c.name + "' (depth " + c.depth + ")  ";
            Debug.LogWarning("ThirdPersonCamera: several cameras are enabled: " + names +
                             "The one with the highest depth is displayed. Disable the others.");
        }

        Behaviour oldCamera = cam.GetComponent("TopDownCamera") as Behaviour;
        if (oldCamera != null && oldCamera.enabled)
        {
            Debug.LogWarning("ThirdPersonCamera: TopDownCamera was also on the camera. It is disabled now.");
            oldCamera.enabled = false;
        }

        if (cam.GetComponent("CinemachineBrain") != null)
            Debug.LogWarning("ThirdPersonCamera: a CinemachineBrain is on the camera and overrides its position. " +
                             "Remove or disable it.");

        if (cam.GetComponent<Animator>() != null)
            Debug.LogWarning("ThirdPersonCamera: an Animator is on the camera and can override its position.");

        if (cam.transform.parent != null)
            Debug.LogWarning("ThirdPersonCamera: the camera is a child of '" + cam.transform.parent.name +
                             "'. Move it to the root of the Hierarchy.");
    }
}