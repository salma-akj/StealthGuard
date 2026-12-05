using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Main Camera.
// All values update LIVE: press Play and drag the sliders until the view feels right.
public class TopDownCamera : MonoBehaviour
{
    [Tooltip("Leave empty to find the object tagged 'Player'")]
    public Transform target;

    [Header("Position (tweak live in Play mode)")]
    [Range(4f, 30f)]  public float height = 12f;     // how high above the player
    [Range(0.5f, 20f)] public float distance = 6f;   // how far behind (small = almost straight down)
    [Range(0f, 360f)] public float yaw = 0f;         // 0 = classic, 45 = isometric-style corner view
    public Vector3 targetOffset = new Vector3(0f, 1f, 0f); // aim at the chest, not the feet

    [Header("Feel")]
    public float smoothTime = 0.12f;                 // lower = snappier

    [Header("Zoom (mouse wheel)")]
    public bool scrollToZoom = true;
    public float zoomStep = 1f;
    public Vector2 heightLimits = new Vector2(6f, 25f);

    private Vector3 velocity;

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target != null)
        {
            transform.position = ComputeDesiredPosition();
            transform.rotation = Quaternion.LookRotation(target.position + targetOffset - transform.position);
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (scrollToZoom && Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                float newHeight = Mathf.Clamp(height - Mathf.Sign(scroll) * zoomStep,
                                              heightLimits.x, heightLimits.y);
                distance = Mathf.Max(0.5f, distance * (newHeight / height));
                height = newHeight;
            }
        }

        Vector3 focus = target.position + targetOffset;
        Vector3 desired = ComputeDesiredPosition();

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        transform.rotation = Quaternion.LookRotation(focus - desired);
    }

    private Vector3 ComputeDesiredPosition()
    {
        Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -distance);
        return target.position + targetOffset + offset;
    }
}