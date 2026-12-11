using UnityEngine;
using UnityEngine.InputSystem;

// Put on the MissionFile object. Walk close and press E to take the secret file.
public class ObjectivePickup : MonoBehaviour
{
    [Header("Interaction")]
    public float interactDistance = 1.8f;
    public Key interactKey = Key.E;
    public string prompt = "Press E to take the secret file";

    [Header("Look (so the file is easy to spot)")]
    public float spinSpeed = 45f;
    public float bobHeight = 0.03f;
    public float bobSpeed = 2f;

    private Transform player;
    private Vector3 startPosition;
    private bool taken;

    void Start()
    {
        startPosition = transform.position;
        player = PlayerLocator.Find();
    }

    void Update()
    {
        if (taken) return;

        // A slowly spinning, floating file is easy to see on the desk
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);

        GameManager game = GameManager.Instance;
        if (game == null || game.State != GameManager.GameState.Playing) return;

        if (player == null)
        {
            player = PlayerLocator.Find();
            if (player == null) return;
        }

        Vector3 delta = player.position - startPosition;
        delta.y = 0f;
        if (delta.magnitude > interactDistance) return;

        game.ShowPrompt(prompt);

        Keyboard kb = Keyboard.current;
        if (kb != null && kb[interactKey].wasPressedThisFrame)
            Take();
    }

    private void Take()
    {
        taken = true;
        GameManager.Instance.FileTaken();
        gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}