using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Put this script on the PLAYER (the parent object that has SpyMovement), NOT on the camera.
//   V = switch between THIRD PERSON (locked behind his back) and FIRST PERSON (mouse look).
// First person: the mouse turns the Spy and looks up/down. Esc = release the mouse, click = capture it again.
public class ThirdPersonCamera : MonoBehaviour
{
    public enum ViewMode { ThirdPerson, FirstPerson }

    [Header("Camera")]
    [Tooltip("Optional. Leave empty to use the camera tagged MainCamera")]
    public Camera cameraToControl;

    [Header("View")]
    public ViewMode startMode = ViewMode.ThirdPerson;
    public Key toggleKey = Key.V;
    [Tooltip("Seconds for the smooth transition between the two views")]
    public float blendTime = 0.3f;

    [Header("Third person")]
    public float distance = 4f;
    public float pivotHeight = 1.6f;
    public float shoulderOffset = 0f;
    [Range(-10f, 60f)] public float pitch = 15f;
    public float followSmoothTime = 0.06f;
    [Tooltip("0 = rigidly locked behind the player. 0.1-0.3 = soft turn")]
    public float rotationSmoothTime = 0.6f;
    [Tooltip("Maximum degrees per second the camera may rotate. 0 = no limit")]
    public float maxRotationSpeed = 50f;

    [Header("First person")]
    public float eyeHeight = 1.6f;
    public float crouchEyeHeight = 1.0f;
    public float eyeForwardOffset = 0.15f;
    public float firstPersonFov = 75f;
    public float mouseSensitivity = 0.10f;
    public Vector2 pitchLimits = new Vector2(-80f, 80f);
    [Tooltip("The Spy's body is invisible in first person (its shadow stays)")]
    public bool hideModelInFirstPerson = true;

    [Header("Walls (third person)")]
    public LayerMask collisionMask = ~0;
    public float collisionRadius = 0.2f;

    public ViewMode CurrentMode => mode;

    private Camera cam;
    private PlayerStealth stealth;
    private Renderer[] renderers;
    private ViewMode mode;
    private float blend;              // 0 = third person, 1 = first person
    private float yaw, yawVelocity;
    private Vector3 smoothPivot, pivotVelocity;
    private float fpPitch;
    private float currentEyeHeight, eyeVelocity;
    private float thirdFov, thirdNear;
    private bool modelHidden;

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

        stealth = GetComponent<PlayerStealth>();
        renderers = GetComponentsInChildren<Renderer>(true);
        thirdFov = cam.fieldOfView;
        thirdNear = cam.nearClipPlane;

        mode = startMode;
        blend = mode == ViewMode.FirstPerson ? 1f : 0f;
        yaw = transform.eulerAngles.y;
        smoothPivot = GetPivot();
        currentEyeHeight = eyeHeight;
        ApplyCursor();

        Debug.Log("ThirdPersonCamera: controlling camera '" + cam.name + "' and following '" + name +
                  "' (press " + toggleKey + " to switch view)");

        UpdateCamera();
    }

    void LateUpdate()
    {
        if (cam == null) return;
        UpdateCamera();
    }

    // ------------------------------------------------------------------ Update

    private void UpdateCamera()
    {
        HandleToggle();
        HandleFirstPersonMouse();

        blend = Mathf.MoveTowards(blend, mode == ViewMode.FirstPerson ? 1f : 0f,
                                  Time.deltaTime / Mathf.Max(0.01f, blendTime));
        float t = Mathf.SmoothStep(0f, 1f, blend);

        // The third-person rig keeps following even in first person, so switching back is smooth
        float maxYawSpeed = maxRotationSpeed > 0f ? maxRotationSpeed : Mathf.Infinity;
        yaw = Mathf.SmoothDampAngle(yaw, transform.eulerAngles.y, ref yawVelocity, rotationSmoothTime, maxYawSpeed);
        smoothPivot = Vector3.SmoothDamp(smoothPivot, GetPivot(), ref pivotVelocity, followSmoothTime);

        float targetEye = (stealth != null && stealth.IsCrouching) ? crouchEyeHeight : eyeHeight;
        currentEyeHeight = Mathf.SmoothDamp(currentEyeHeight, targetEye, ref eyeVelocity, 0.1f);

        ComputeThirdPerson(out Vector3 thirdPosition, out Quaternion thirdRotation);
        ComputeFirstPerson(out Vector3 firstPosition, out Quaternion firstRotation);

        cam.transform.SetPositionAndRotation(Vector3.Lerp(thirdPosition, firstPosition, t),
                                             Quaternion.Slerp(thirdRotation, firstRotation, t));
        cam.fieldOfView = Mathf.Lerp(thirdFov, firstPersonFov, t);
        cam.nearClipPlane = t > 0.5f ? 0.05f : thirdNear;

        SetModelHidden(hideModelInFirstPerson && t >= 0.98f);
    }

    private Vector3 GetPivot()
    {
        return transform.position + Vector3.up * pivotHeight;
    }

    private void ComputeThirdPerson(out Vector3 position, out Quaternion rotation)
    {
        rotation = Quaternion.Euler(pitch, yaw, 0f);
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

        position = desired;
    }

    private void ComputeFirstPerson(out Vector3 position, out Quaternion rotation)
    {
        position = transform.position + Vector3.up * currentEyeHeight + transform.forward * eyeForwardOffset;
        rotation = Quaternion.Euler(fpPitch, transform.eulerAngles.y, 0f);
    }

    // ------------------------------------------------------------------ Input

    private void HandleToggle()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb[toggleKey].wasPressedThisFrame)
            SetMode(mode == ViewMode.FirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson);
    }

    public void SetMode(ViewMode newMode)
    {
        mode = newMode;
        ApplyCursor();
        Debug.Log("Camera view: " + mode);
    }

    private void HandleFirstPersonMouse()
    {
        if (mode != ViewMode.FirstPerson) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            LockCursor(false);

        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            LockCursor(true);

        if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 delta = mouse.delta.ReadValue();
        transform.Rotate(0f, delta.x * mouseSensitivity, 0f);                       // the mouse turns the Spy
        fpPitch = Mathf.Clamp(fpPitch - delta.y * mouseSensitivity, pitchLimits.x, pitchLimits.y);
    }

    private void ApplyCursor()
    {
        LockCursor(mode == ViewMode.FirstPerson);
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // ------------------------------------------------------------------ Model visibility

    // Hidden = invisible body but the shadow stays (so you still see your shadow in first person)
    private void SetModelHidden(bool hidden)
    {
        if (hidden == modelHidden) return;
        modelHidden = hidden;

        ShadowCastingMode shadowMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        foreach (Renderer r in renderers)
        {
            if (r != null) r.shadowCastingMode = shadowMode;
        }
    }

    // ------------------------------------------------------------------ Diagnostics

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
            Debug.LogWarning("ThirdPersonCamera: a CinemachineBrain is on the camera and overrides its position.");

        if (cam.GetComponent<Animator>() != null)
            Debug.LogWarning("ThirdPersonCamera: an Animator is on the camera and can override its position.");

        if (cam.transform.parent != null)
            Debug.LogWarning("ThirdPersonCamera: the camera is a child of '" + cam.transform.parent.name +
                             "'. Move it to the root of the Hierarchy.");
    }
}