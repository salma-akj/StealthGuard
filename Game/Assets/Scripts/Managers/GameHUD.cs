using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(GameManager))]
public class GameHUD : MonoBehaviour
{
    private GameManager game;
    private PlayerThrow thrower;

    private GUIStyle labelStyle, centerStyle, titleStyle, buttonStyle, hintStyle;

    // One line per guard in the top-right panel
    private struct GuardStatus
    {
        public string name;
        public int level;   // 0 = calm, 1 = suspicious, 2 = searching, 3 = chasing
    }
    private readonly List<GuardStatus> guards = new List<GuardStatus>();

    // Stats shown on the end screen
    private int timesSpotted;
    private bool anyChasing;

    void Awake()
    {
        game = GetComponent<GameManager>();
    }

    void Start()
    {
        Transform player = PlayerLocator.Find();
        if (player != null) thrower = player.GetComponent<PlayerThrow>();
    }

    void Update()
    {
        if (game == null || game.State != GameManager.GameState.Playing) return;

        CollectGuards();

        bool chasing = false;
        foreach (GuardStatus guard in guards)
            if (guard.level == 3) chasing = true;

        if (chasing && !anyChasing) timesSpotted++;     // a new chase has just started
        anyChasing = chasing;
    }

    void OnGUI()
    {
        if (game == null) return;
        BuildStyles();

        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        if (game.State == GameManager.GameState.Playing) DrawHud(width);
        else DrawEndScreen(width);
    }

    // ------------------------------------------------------------------ In-game HUD

    private void DrawHud(float width)
    {
        // Red pulsing frame while a guard is chasing
        DrawDangerFrame(width);

        // Top-left panel: objective, bottles, time, times spotted
        DrawRect(new Rect(20, 20, 640, 182), new Color(0f, 0f, 0f, 0.45f));

        string objective = game.HasFile ? "Objective: reach the EXIT" : "Objective: steal the SECRET FILE";
        DrawText(new Rect(36, 28, 620, 40), objective, labelStyle, game.HasFile ? new Color(0.5f, 1f, 0.5f) : Color.white);

        string bottles = thrower != null ? "Bottles (G): " + thrower.BottlesLeft : "";
        DrawText(new Rect(36, 70, 620, 40), bottles, labelStyle, Color.white);

        DrawText(new Rect(36, 112, 620, 40), "Time: " + game.ElapsedTime.ToString("F0") + " s", labelStyle, Color.white);

        DrawText(new Rect(36, 154, 620, 40), "Times spotted: " + timesSpotted, labelStyle,
                 timesSpotted == 0 ? new Color(0.5f, 1f, 0.5f) : Color.white);

        // Top-center: alert level of the guards
        Color alertColor;
        string alert = AlertLabel(out alertColor);
        DrawText(new Rect(width / 2f - 300, 24, 600, 50), alert, centerStyle, alertColor);

        // Top-right: what EACH guard is doing
        DrawGuardStatus(width);

        // Bottom-center: interaction prompt and messages
        DrawText(new Rect(width / 2f - 500, 860, 1000, 50), game.CurrentPrompt, centerStyle, Color.white);
        DrawText(new Rect(width / 2f - 500, 920, 1000, 50), game.CurrentMessage, centerStyle, new Color(1f, 0.9f, 0.4f));

        // Bottom-left: controls reminder
        DrawText(new Rect(20, 1030, 1400, 36),
                 "Move: W/S, turn: A/D (or arrows)  |  Shift: run  |  Ctrl: crouch  |  E: interact  |  G: throw bottle  |  V: change view",
                 hintStyle, new Color(1f, 1f, 1f, 0.8f));
    }

    // ------------------------------------------------------------------ Status of each guard

    private void CollectGuards()
    {
        guards.Clear();

        // Guards that use the enum brain (GuardController)
        foreach (GuardController guard in GuardController.All)
        {
            int level = 0;
            switch (guard.CurrentState)
            {
                case GuardController.GuardState.Chase:      level = 3; break;
                case GuardController.GuardState.Search:     level = 2; break;
                case GuardController.GuardState.Suspicious: level = 1; break;
            }
            guards.Add(new GuardStatus { name = guard.name, level = level });
        }

        // Guards that use the IState brain (GuardAI)
        foreach (GuardAI guard in GuardAI.All)
            guards.Add(new GuardStatus { name = guard.name, level = guard.AlertLevel });

        // Same order every frame (Guard_01 first)
        guards.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
    }

    private void DrawGuardStatus(float width)
    {
        CollectGuards();
        if (guards.Count == 0) return;

        const float panelWidth = 470f;
        const float rowHeight = 44f;
        float x = width - panelWidth - 20f;

        DrawRect(new Rect(x, 20, panelWidth, 16f + rowHeight * guards.Count), new Color(0f, 0f, 0f, 0.45f));

        for (int i = 0; i < guards.Count; i++)
        {
            Color color;
            string text = GuardLevelText(guards[i].level, out color);
            float y = 26f + rowHeight * i;

            DrawText(new Rect(x + 16, y, 190, 40), guards[i].name, labelStyle, Color.white);
            DrawText(new Rect(x + 210, y, panelWidth - 220, 40), text, labelStyle, color);
        }
    }

    private static string GuardLevelText(int level, out Color color)
    {
        switch (level)
        {
            case 3:  color = new Color(1f, 0.25f, 0.25f); return "CHASING!";
            case 2:  color = new Color(1f, 0.6f, 0.2f);   return "Searching";
            case 1:  color = new Color(1f, 0.9f, 0.3f);   return "Suspicious";
            default: color = new Color(0.5f, 1f, 0.5f);   return "Patrolling";
        }
    }

    private string AlertLabel(out Color color)
    {
        int worst = 0;
        foreach (GuardController guard in GuardController.All)
        {
            int level = 0;
            switch (guard.CurrentState)
            {
                case GuardController.GuardState.Chase:      level = 3; break;
                case GuardController.GuardState.Search:     level = 2; break;
                case GuardController.GuardState.Suspicious: level = 1; break;
            }
            if (level > worst) worst = level;
        }

        // Guards that use the IState brain (GuardAI)
        foreach (GuardAI guard in GuardAI.All)
        {
            if (guard.AlertLevel > worst) worst = guard.AlertLevel;
        }

        switch (worst)
        {
            case 3:  color = new Color(1f, 0.25f, 0.25f); return "SPOTTED!";
            case 2:  color = new Color(1f, 0.6f, 0.2f);   return "SEARCHING...";
            case 1:  color = new Color(1f, 0.9f, 0.3f);   return "SUSPICIOUS...";
            default: color = new Color(0.5f, 1f, 0.5f);   return "UNDETECTED";
        }
    }

    // ------------------------------------------------------------------ Victory / Defeat

    private void DrawEndScreen(float width)
    {
        bool won = game.State == GameManager.GameState.Won;

        DrawRect(new Rect(0, 0, width, 1080), new Color(0f, 0f, 0f, 0.75f));

        DrawText(new Rect(0, 230, width, 130), won ? "MISSION COMPLETE" : "YOU WERE CAUGHT",
                 titleStyle, won ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.3f, 0.3f));

        DrawText(new Rect(0, 380, width, 50),
                 "Time: " + game.ElapsedTime.ToString("F1") + " s     Times spotted: " + timesSpotted,
                 centerStyle, Color.white);

        if (won)
        {
            Color rankColor;
            string rank = Rank(out rankColor);
            DrawText(new Rect(0, 445, width, 60), "Rank: " + rank, centerStyle, rankColor);
        }

        // Which buttons make sense depends on the scene order in the Build Settings:
        // 0 = main menu, 1 = level 1, 2 = level 2 ...
        int level = SceneManager.GetActiveScene().buildIndex;
        bool inBuild = level >= 1;
        bool hasNext = won && inBuild && level + 1 < SceneManager.sceneCountInBuildSettings;

        string[] labels;
        if (hasNext) labels = new[] { "Next level", "Restart (R)", "Main menu", "Quit" };
        else if (inBuild) labels = new[] { "Restart (R)", "Main menu", "Quit" };
        else labels = new[] { "Restart (R)", "Quit" };

        const float buttonWidth = 300f;
        const float gap = 30f;
        float total = labels.Length * buttonWidth + (labels.Length - 1) * gap;
        float x = (width - total) / 2f;

        for (int i = 0; i < labels.Length; i++)
        {
            if (GUI.Button(new Rect(x + i * (buttonWidth + gap), 640, buttonWidth, 80), labels[i], buttonStyle))
                OnEndButton(labels[i], level);
        }
    }

    private void OnEndButton(string label, int level)
    {
        switch (label)
        {
            case "Next level":  LoadScene(level + 1); break;
            case "Main menu":   LoadScene(0); break;
            case "Quit":        game.QuitGame(); break;
            default:            game.Restart(); break;
        }
    }

    private static void LoadScene(int buildIndex)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(buildIndex);
    }

    // S = never spotted, A = once, B = 2-3 times, C = more
    private string Rank(out Color color)
    {
        if (timesSpotted == 0) { color = new Color(1f, 0.85f, 0.2f); return "S"; }
        if (timesSpotted == 1) { color = new Color(0.5f, 1f, 0.5f);  return "A"; }
        if (timesSpotted <= 3) { color = Color.white;                return "B"; }
        color = new Color(1f, 0.6f, 0.4f);
        return "C";
    }

    // Red pulsing border: layered bars give a soft fade towards the centre
    private void DrawDangerFrame(float width)
    {
        if (!anyChasing) return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
        Color color = new Color(1f, 0f, 0f, 0.06f + 0.08f * pulse);

        for (int i = 1; i <= 4; i++)
        {
            float t = 28f * i;
            DrawRect(new Rect(0, 0, width, t), color);
            DrawRect(new Rect(0, 1080f - t, width, t), color);
            DrawRect(new Rect(0, 0, t, 1080), color);
            DrawRect(new Rect(width - t, 0, t, 1080), color);
        }
    }

    // ------------------------------------------------------------------ Drawing helpers

    private void BuildStyles()
    {
        if (labelStyle != null) return;

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 30;
        labelStyle.fontStyle = FontStyle.Bold;

        centerStyle = new GUIStyle(labelStyle);
        centerStyle.alignment = TextAnchor.MiddleCenter;
        centerStyle.fontSize = 36;

        titleStyle = new GUIStyle(labelStyle);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.fontSize = 90;

        hintStyle = new GUIStyle(labelStyle);
        hintStyle.fontSize = 22;
        hintStyle.fontStyle = FontStyle.Normal;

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

    // Text with a dark shadow so it stays readable on any background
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