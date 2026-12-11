using UnityEngine;

// One object in the scene (Managers/AlertManager).
// When a guard starts chasing, it calls RaiseAlert: every OTHER guard goes to the last known position.
public class AlertManager : MonoBehaviour
{
    public static AlertManager Instance { get; private set; }

    // last known position of the player, guard that raised the alert
    public static event System.Action<Vector3, GuardController> Alerted;

    [Tooltip("Minimum seconds between two alerts")]
    [SerializeField] private float cooldown = 1f;

    private float lastAlertTime = -999f;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void RaiseAlert(Vector3 lastKnownPosition, GuardController source)
    {
        if (Time.time - lastAlertTime < cooldown) return;
        lastAlertTime = Time.time;

        Debug.Log("AlertManager: " + source.name + " is chasing the player. " +
                  "Other guards go to " + lastKnownPosition.ToString("F1"));

        Alerted?.Invoke(lastKnownPosition, source);
    }
}