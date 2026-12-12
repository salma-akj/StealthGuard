
using UnityEngine;

// Allows both GuardController and GuardAI to communicate.
public class AlertManager : MonoBehaviour
{
    public static AlertManager Instance { get; private set; }

    // Position of the player and the guard that raised the alert.
    public static event System.Action<Vector3, Component> Alerted;

    [Tooltip("Minimum seconds between two alerts")]
    [SerializeField] private float cooldown = 1f;

    private float lastAlertTime = -999f;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void RaiseAlert(Vector3 lastKnownPosition, Component source)
    {
        if (Time.time - lastAlertTime < cooldown)
            return;

        lastAlertTime = Time.time;

        Debug.Log("AlertManager: " + source.name +
                  " is chasing the player. Other guards go to " +
                  lastKnownPosition.ToString("F1"));

        Alerted?.Invoke(lastKnownPosition, source);
    }
}
