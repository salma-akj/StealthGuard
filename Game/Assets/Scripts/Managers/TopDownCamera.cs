using UnityEngine;

// Attach to the Main Camera. Fixed angle, follows the player from above.
public class TopDownCamera : MonoBehaviour
{
    [Tooltip("Leave empty to find the object tagged 'Player'")]
    public Transform target;

    [Tooltip("Camera position relative to the player. More Y = more top-down.")]
    public Vector3 offset = new Vector3(0f, 10f, -6f);

    [Tooltip("Lower = snappier, higher = smoother")]
    public float smoothTime = 0.15f;

    private Vector3 velocity;

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        // Fixed rotation, looking at the player from the offset direction
        transform.rotation = Quaternion.LookRotation(-offset);

        if (target != null)
            transform.position = target.position + offset;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}