using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// One object in the scene (Managers/GameManager), together with GameHUD.
// Rules: a guard catches the player = defeat. File taken AND exit reached = victory.
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Won, Lost }

    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Playing;
    public bool HasFile { get; private set; }
    public float ElapsedTime { get; private set; }
    public string EndReason { get; private set; } = "";

    private string prompt = "";
    private float promptUntil;
    private string message = "";
    private float messageUntil;

    // Text shown in the middle-bottom of the screen
    public string CurrentPrompt => Time.unscaledTime < promptUntil ? prompt : "";
    public string CurrentMessage => Time.unscaledTime < messageUntil ? message : "";

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;     // a previous game may have ended with the time frozen
    }

    void OnEnable()
    {
    GuardController.PlayerCaught += OnPlayerCaught;
    GuardAI.PlayerCaught += OnPlayerCaught;
    }

    void OnDisable()
    {
    GuardController.PlayerCaught -= OnPlayerCaught;
    GuardAI.PlayerCaught -= OnPlayerCaught;
   }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            ElapsedTime += Time.deltaTime;
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
            Restart();
    }

    // ------------------------------------------------------------------ Called by the objectives

    // Shown for a very short time: call it every frame while the player is near the object
    public void ShowPrompt(string text)
    {
        prompt = text;
        promptUntil = Time.unscaledTime + 0.15f;
    }

    public void ShowMessage(string text, float seconds = 3f)
    {
        message = text;
        messageUntil = Time.unscaledTime + seconds;
    }

    public void FileTaken()
    {
        if (State != GameState.Playing || HasFile) return;

        HasFile = true;
        ShowMessage("Secret file acquired! Now reach the exit.", 4f);
        Debug.Log("Objective: secret file taken after " + ElapsedTime.ToString("F1") + " s");
    }

    public void ReachedExit()
    {
        if (State != GameState.Playing) return;

        if (!HasFile)
        {
            ShowMessage("You need the secret file before leaving.", 2.5f);
            return;
        }

        EndGame(GameState.Won, "file taken and exit reached");
    }

    private void OnPlayerCaught()
    {
        if (State != GameState.Playing) return;
        EndGame(GameState.Lost, "caught by a guard");
    }

    // ------------------------------------------------------------------ End of the game

    private void EndGame(GameState result, string reason)
    {
        State = result;
        EndReason = reason;
        Debug.Log("GAME OVER: " + result + " (" + reason + ") after " + ElapsedTime.ToString("F1") + " s");

        DisablePlayerControl();

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void DisablePlayerControl()
    {
        Transform player = PlayerLocator.Find();
        if (player == null) return;

        Disable<SpyMovement>(player);
        Disable<ThirdPersonCamera>(player);   // otherwise it would capture the mouse again on click
        Disable<PlayerThrow>(player);
    }

    private static void Disable<T>(Transform root) where T : Behaviour
    {
        T component = root.GetComponent<T>();
        if (component != null) component.enabled = false;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

// Finds the player (the object tagged "Player" that has PlayerStealth)
public static class PlayerLocator
{
    public static Transform Find()
    {
        GameObject[] tagged = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject go in tagged)
        {
            if (go.GetComponent<PlayerStealth>() != null)
                return go.transform;
        }

        return tagged.Length > 0 ? tagged[0].transform : null;
    }
}