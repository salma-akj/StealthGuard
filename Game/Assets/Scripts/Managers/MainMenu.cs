using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Main menu. Put it on an empty object in the MainMenu scene: it is the only script that scene needs.
// The scenes you load must be in the Build Settings (File > Build Profiles > Scene List).
public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string level1Scene = "Office";
    public string level2Scene = "Office_Hard";

    [Header("Texts")]
    public string gameTitle = "STEALTH GUARD";
    public string tagline = "Steal the file. Reach the exit. Do not get caught.";
    public string credits = "A project by Salma AK and Sara Aitoufel";

    private bool showControls;
    private GUIStyle titleStyle, taglineStyle, buttonStyle, textStyle, smallStyle;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (showControls && kb != null && kb.escapeKey.wasPressedThisFrame)
            showControls = false;
    }

    void OnGUI()
    {
        BuildStyles();

        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        // Dark background with a red "scanner" line moving up and down
        DrawRect(new Rect(0, 0, width, 1080), new Color(0.03f, 0.04f, 0.07f, 1f));
        float scanY = Mathf.PingPong(Time.time * 160f, 1080f);
        DrawRect(new Rect(0, scanY - 70f, width, 70f), new Color(1f, 0f, 0f, 0.05f));
        DrawRect(new Rect(0, scanY, width, 3f), new Color(1f, 0.1f, 0.1f, 0.6f));

        DrawText(new Rect(0, 120, width, 130), gameTitle, titleStyle, Color.white);
        DrawText(new Rect(0, 250, width, 50), tagline, taglineStyle, new Color(1f, 0.35f, 0.35f));

        if (showControls) DrawControls(width);
        else DrawMainButtons(width);

        DrawText(new Rect(0, 1020, width, 40), credits, smallStyle, new Color(1f, 1f, 1f, 0.5f));
    }

    // ------------------------------------------------------------------ Screens

    private void DrawMainButtons(float width)
    {
        float x = width / 2f - 260f;

        if (GUI.Button(new Rect(x, 400, 520, 80), "Play - Level 1", buttonStyle))
            LoadLevel(level1Scene);

        // If the hard level is not in the Build Settings, the button is greyed out (the game still works)
        bool level2Available = Application.CanStreamedLevelBeLoaded(level2Scene);
        GUI.enabled = level2Available;
        if (GUI.Button(new Rect(x, 500, 520, 80), level2Available ? "Play - Level 2 (hard)" : "Level 2 (not available)", buttonStyle))
            LoadLevel(level2Scene);
        GUI.enabled = true;

        if (GUI.Button(new Rect(x, 600, 520, 80), "Controls", buttonStyle))
            showControls = true;

        if (GUI.Button(new Rect(x, 700, 520, 80), "Quit", buttonStyle))
            QuitGame();
    }

    private void DrawControls(float width)
    {
        float x = width / 2f - 380f;
        DrawRect(new Rect(x - 30, 350, 800, 560), new Color(0f, 0f, 0f, 0.6f));

        string[,] rows =
        {
            { "W / S",   "Walk forward / backward" },
            { "A / D",   "Turn left / right" },
            { "Shift",   "Run (fast and loud)" },
            { "Ctrl",    "Crouch (slow and quiet)" },
            { "E",       "Take the file" },
            { "G",       "Throw a bottle to distract a guard" },
            { "V",       "First / third person" },
            { "R",       "Restart after the game ends" },
        };

        for (int i = 0; i < rows.GetLength(0); i++)
        {
            float y = 370f + i * 52f;
            DrawText(new Rect(x, y, 200, 44), rows[i, 0], textStyle, new Color(1f, 0.85f, 0.3f));
            DrawText(new Rect(x + 200, y, 560, 44), rows[i, 1], textStyle, Color.white);
        }

        if (GUI.Button(new Rect(width / 2f - 150f, 800, 300, 80), "Back", buttonStyle))
            showControls = false;
    }

    // ------------------------------------------------------------------ Actions

    private void LoadLevel(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------ Drawing helpers

    private void BuildStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.fontSize = 110;
        titleStyle.fontStyle = FontStyle.Bold;

        taglineStyle = new GUIStyle(titleStyle);
        taglineStyle.fontSize = 34;
        taglineStyle.fontStyle = FontStyle.Normal;

        textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 32;
        textStyle.fontStyle = FontStyle.Bold;

        smallStyle = new GUIStyle(taglineStyle);
        smallStyle.fontSize = 22;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 34;
        buttonStyle.fontStyle = FontStyle.Bold;
    }

    private static void DrawRect(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private static void DrawText(Rect rect, string text, GUIStyle style, Color color)
    {
        if (string.IsNullOrEmpty(text)) return;

        Color old = style.normal.textColor;

        style.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, style);

        style.normal.textColor = color;
        GUI.Label(rect, text, style);

        style.normal.textColor = old;
    }
}