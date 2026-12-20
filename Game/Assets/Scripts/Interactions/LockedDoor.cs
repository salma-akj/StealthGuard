using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
public class LockedDoor : MonoBehaviour
{
    public enum OpenStyle { Slide, Hinge }

    [Header("Lock")]
    [Tooltip("Must be the same text as the Key Id of the keycard")]
    public string keyId = "red";
    [Tooltip("The door opens by itself when you arrive with the card. Untick to press E instead")]
    public bool autoOpen = true;
    [Tooltip("The door opens when the player is closer than this (metres)")]
    public float openDistance = 2.0f;

    [Header("Closing behind the player")]
    public bool closeBehind = true;
    [Tooltip("The door starts to close when the player is farther than this")]
    public float closeDistance = 3.2f;
    [Tooltip("Seconds the player must stay away before the door closes")]
    public float closeDelay = 0.8f;
    [Tooltip("The door never closes while a guard is closer than this, so nobody is trapped in the doorway")]
    public float guardClearance = 2.0f;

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
    public AudioClip closeClip;
    public AudioClip lockedClip;

    public bool IsOpen { get { return wantOpen; } }

    private Transform player;
    private Vector3 closedPosition;
    private Quaternion closedRotation;
    private Bounds closedBounds;
    private BoxCollider box;
    private Collider[] colliders;
    private NavMeshObstacle obstacle;

    private bool wantOpen;
    private float progress;               // 0 = closed, 1 = open
    private float farTimer;
    private float nextLockedSound;
    private bool unlockedOnce;

    void Awake()
    {
        closedPosition = transform.position;
        closedRotation = transform.rotation;
        box = GetComponent<BoxCollider>();
        closedBounds = box.bounds;
        colliders = GetComponentsInChildren<Collider>();

        // While closed, the door also blocks the guards' NavMesh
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
        // Animation towards open (1) or closed (0)
        float target = wantOpen ? 1f : 0f;
        if (!Mathf.Approximately(progress, target))
            Move(Mathf.MoveTowards(progress, target, Time.deltaTime / Mathf.Max(0.05f, openTime)));

        GameManager game = GameManager.Instance;
        if (game == null || game.State != GameManager.GameState.Playing) return;

        if (player == null)
        {
            player = PlayerLocator.Find();
            if (player == null) return;
        }

        float distance = DistanceTo(player.position);

        if (!wantOpen)
        {
            if (distance > openDistance) return;

            if (KeyRing.Has(keyId))
            {
                if (autoOpen)
                {
                    SetOpen(true);
                }
                else
                {
                    game.ShowPrompt("Press E to open the door");
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (kb != null && kb.eKey.wasPressedThisFrame) SetOpen(true);
                }
            }
            else
            {
                game.ShowPrompt("Locked. You need the keycard.");
                if (Time.time >= nextLockedSound)
                {
                    nextLockedSound = Time.time + 4f;
                    if (lockedClip != null) AudioSource.PlayClipAtPoint(lockedClip, transform.position, 1f);
                }
            }
        }
        else if (closeBehind)
        {
            // Close once the player is away and no guard is standing at the door
            if (distance > closeDistance && !GuardNearby())
            {
                farTimer += Time.deltaTime;
                if (farTimer >= closeDelay) SetOpen(false);
            }
            else
            {
                farTimer = 0f;
            }
        }
    }

    public void SetOpen(bool open)
    {
        if (wantOpen == open) return;
        wantOpen = open;
        farTimer = 0f;

        // Open: nothing blocks any more. Closed: the door blocks the player, the sight and the guards' path.
        foreach (Collider c in colliders) c.enabled = !open;
        obstacle.enabled = !open;

        AudioClip clip = open ? openClip : closeClip;
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 1f);

        if (open && !unlockedOnce)
        {
            unlockedOnce = true;
            GameManager game = GameManager.Instance;
            if (game != null) game.ShowMessage("Door unlocked!", 2.5f);
        }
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

    // Distance on the floor from a point to the closed door (so wide doors work too)
    private float DistanceTo(Vector3 point)
    {
        Vector3 delta = point - closedBounds.ClosestPoint(point);
        delta.y = 0f;
        return delta.magnitude;
    }

    private bool GuardNearby()
    {
        foreach (GuardController guard in GuardController.All)
            if (DistanceTo(guard.transform.position) < guardClearance) return true;

        foreach (GuardAI guard in GuardAI.All)
            if (DistanceTo(guard.transform.position) < guardClearance) return true;

        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, openDistance);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, closeDistance);
    }
}