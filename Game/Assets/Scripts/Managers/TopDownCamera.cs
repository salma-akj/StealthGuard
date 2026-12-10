using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Main Camera. It always follows the Spy, keeping the same angle.
//  - Keep Scene Angle OFF: the angle comes from the sliders (height / distance / yaw), live in Play mode.
//  - Keep Scene Angle ON : the camera keeps EXACTLY the position/rotation it has in the Scene when you press Play.
public class TopDownCamera : MonoBehaviour
{
    [Tooltip("Leave empty: the script finds the object that has the SpyMovement script")]
    public Transform target;

    [Header("View")]
    [Tooltip("ON = use the camera's own placement in the Scene as the angle. OFF = use the sliders below.")]
    public bool keepSceneAngle = false;

    [Header("Sliders (used when Keep Scene Angle is OFF)")]
    [Range(4f, 30f)]   public float height = 12f;     // how high above the player
    [Range(0.5f, 20f)] public float distance = 6f;    // how far behind (small = almost straight down)
    [Range(0f, 360f)]  public float yaw = 0f;         // 0 = classic, 45 = isometric-style corner view
    public Vector3 targetOffset = new Vector3(0f, 1f, 0f); // aim at the chest, not the feet

    [Header("Feel")]
    public float smoothTime = 0.12f;                  // lower = snappier

    [Header("Zoom (mouse wheel)")]
    public bool scrollToZoom = true;
    public float zoomSensitivity = 0.1f;              // fraction per wheel tick
    public Vector2 zoomLimits = new Vector2(0.5f, 2f);

    private Vector3 sceneOffset;
    private Quaternion sceneRotation;
    private float zoom = 1f;
    private Vector3 velocity;
    private bool initialized;

    void LateUpdate()
    {
        if (target == null)
        {
            ResolveTarget();
            if (target == null) return;
        }

        if (!initialized)
            Initialize();

        HandleZoom();

        ComputeView(out Vector3 position, out Quaternion rotation);
        transform.position = Vector3.SmoothDamp(transform.position, position, ref velocity, smoothTime);
        transform.rotation = rotation;
    }

    private void Initialize()
    {
        // Remember the camera's placement in the Scene (used by Keep Scene Angle)
        sceneOffset = transform.position - target.position;
        sceneRotation = transform.rotation;

        // Jump straight to the starting view
        ComputeView(out Vector3 position, out Quaternion rotation);
        transform.SetPositionAndRotation(position, rotation);

        initialized = true;
        Debug.Log("TopDownCamera is following: " + target.name);
    }

    // Prefer the object that really has SpyMovement (the guard or another object might also be tagged "Player")
    private void ResolveTarget()
    {
        GameObject[] tagged = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject go in tagged)
        {
            if (go.GetComponent<SpyMovement>() != null)
            {
                target = go.transform;
                return;
            }
        }

        if (tagged.Length > 0)
            target = tagged[0].transform;
    }

    private void HandleZoom()
    {
        if (!scrollToZoom || Mouse.current == null) return;

        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            zoom = Mathf.Clamp(zoom - Mathf.Sign(scroll) * zoomSensitivity, zoomLimits.x, zoomLimits.y);
    }

    private void ComputeView(out Vector3 position, out Quaternion rotation)
    {
        if (keepSceneAngle)
        {
            position = target.position + sceneOffset * zoom;
            rotation = sceneRotation;
        }
        else
        {
            Vector3 back = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -distance);
            position = target.position + targetOffset + back * zoom;
            rotation = Quaternion.LookRotation(-back);
        }
    }
}