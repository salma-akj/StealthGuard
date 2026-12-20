using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Put on the keycard object. Walk close and press E to take it.
// A LockedDoor with the SAME Key Id opens once the player holds the card.
public class KeyCard : MonoBehaviour
{
    [Header("Card")]
    [Tooltip("Must be the same text as the Key Id of the door it opens")]
    public string keyId = "red";
    public string displayName = "red keycard";

    [Header("Interaction")]
    public float interactDistance = 1.8f;
    public Key interactKey = Key.E;

    [Header("Look (so the card is easy to spot)")]
    public float spinSpeed = 60f;
    public float bobHeight = 0.03f;
    public float bobSpeed = 2f;

    [Header("Sound (optional)")]
    public AudioClip pickupClip;
    [Range(0f, 1f)] public float pickupVolume = 1f;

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

        game.ShowPrompt("Press E to take the " + displayName);

        Keyboard kb = Keyboard.current;
        if (kb != null && kb[interactKey].wasPressedThisFrame)
            Take(game);
    }

    private void Take(GameManager game)
    {
        taken = true;
        KeyRing.Add(keyId);

        if (pickupClip != null)
            AudioSource.PlayClipAtPoint(pickupClip, transform.position, pickupVolume);

        game.ShowMessage("You took the " + displayName + ". Find the locked door!", 4f);
        gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}

// The keys the player is holding. It is emptied every time a scene loads,
// so a restart (R) starts without the card again.
public static class KeyRing
{
    private static readonly HashSet<string> keys = new HashSet<string>();

    public static void Add(string id) { keys.Add(id); }
    public static bool Has(string id) { return keys.Contains(id); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        keys.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        keys.Clear();
    }
}