using UnityEngine;
using UnityEngine.AI;

// Put on the door (the object that fills the doorway).
// - Closed: the door blocks the player, the guards' sight and (through a NavMeshObstacle) the guards' path.
// - The player comes close holding the keycard with the same Key Id: the door opens and stays open.
// Setup: see the guide. The door also needs a NavMesh Modifier with "Ignore From Build" ticked
// before baking, so the NavMesh goes through the doorway.
[RequireComponent(typeof(BoxCollider))]
public class LockedDoor : MonoBehaviour
{
    public enum OpenStyle { Slide, Hinge }

    [Header("Lock")]
    [Tooltip("Must be the same text as the Key Id of the keycard")]
    public string keyId = "red";
    [Tooltip("The door opens by itself when you arrive with the card. Untick to press E instead")]
    public bool autoOpen = true;
    public float interactDistance = 2.0f;

    [Header("Opening")]
    public OpenStyle style = OpenStyle.Slide;
    [Tooltip("Slide: where the door goes when open, in the door's own directions. (0,3.2,0) = it rises. (1.5,0,0) = it slides sideways")]
    public Vector3 slideOffset = new Vector3(0f, 3.2f, 0f);
    [Tooltip("Hinge: angle of the swing in degrees (negative = the other way)")]
    public float hingeAngle = 100f;
    [Tooltip("Hinge: an empty object at the hinge side of the door. Empty = the door turns around its own pivot")]
    public Transform hinge;
    public float openTime = 1.2f;

    [Header("Sound (optional)")]
    public AudioClip openClip;
    public AudioClip lockedClip;

    public bool IsOpen { get; private set; }

    private Transform player;
    private Vector3 closedPosition;
    private Quaternion closedRotation;
    private float progress;               // 0 = closed, 1 = open
    private float nextLockedMessage;
    private NavMeshObstacle obstacle;
    private Collider[] colliders;
    private BoxCollider box;

    void Awake()
    {
        closedPosition = transform.position;
        closedRotation = transform.rotation;
        colliders = GetComponentsInChildren<Collider>();

        // While closed, the door also blocks the guards' NavMesh
        box = GetComponent<BoxCollider>();
        obstacle = GetComponent<NavMeshObstacle>();
        if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = box.center;
        obstacle.size = box.size;
        obstacle.carving = true;
    }

    void Start()
    {
        player = PlayerLocator.Find();
    }

    void Update()
    {
        if (IsOpen)
        {
            if (progress < 1f) Move(progress + Time.deltaTime / Mathf.Max(0.05f, openTime));
            return;
        }

        GameManager game = GameManager.Instance;
        if (game == null || game.State != GameManager.GameState.Playing) return;

        if (player == null)
        {
            player = PlayerLocator.Find();
            if (player == null) return;
        }

        if (DistanceToPlayer() > interactDistance) return;

        if (KeyRing.Has(keyId))
        {
            if (autoOpen)
            {
                Open();
            }
            else
            {
                game.ShowPrompt("Press E to open the door");
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.eKey.wasPressedThisFrame) Open();
            }
        }
        else
        {
            game.ShowPrompt("Locked. You need the keycard.");
            if (Time.time >= nextLockedMessage)
            {
                nextLockedMessage = Time.time + 4f;
                if (lockedClip != null) AudioSource.PlayClipAtPoint(lockedClip, transform.position, 1f);
            }
        }
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        // Stop blocking the player, the guards' sight and the guards' path
        foreach (Collider c in colliders) c.enabled = false;
        obstacle.enabled = false;

        if (openClip != null) AudioSource.PlayClipAtPoint(openClip, transform.position, 1f);

        GameManager game = GameManager.Instance;
        if (game != null) game.ShowMessage("Door unlocked!", 2.5f);
    }

    private void Move(float t)
    {
        progress = Mathf.Clamp01(t);
        float eased = Mathf.SmoothStep(0f, 1f, progress);

        if (style == OpenStyle.Slide)
        {
            transform.position = closedPosition + closedRotation * slideOffset * eased;
        }
        else
        {
            Vector3 pivot = hinge != null ? hinge.position : closedPosition;
            Quaternion turn = Quaternion.AngleAxis(hingeAngle * eased, Vector3.up);
            transform.position = pivot + turn * (closedPosition - pivot);
            transform.rotation = turn * closedRotation;
        }
    }

    private float DistanceToPlayer()
    {
        // Distance from the player to the nearest point of the door (so wide doors work too)
        Vector3 closest = box.enabled ? box.ClosestPoint(player.position) : transform.position;

        Vector3 delta = player.position - closest;
        delta.y = 0f;
        return delta.magnitude;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}