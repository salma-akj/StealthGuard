using UnityEngine;

// Put on the same object as GameManager. Draws the HUD and the Victory / Defeat screens
// with the built-in GUI, so there is no Canvas to set up.
[RequireComponent(typeof(GameManager))]
public class GameHUD : MonoBehaviour
{
    private GameManager game;
    private PlayerThrow thrower;

    private GUIStyle labelStyle, centerStyle, titleStyle, buttonStyle, hintStyle;

    void Awake()
    {
        game = GetComponent<GameManager>();
    }

    void Start()
    {
        Transform player = PlayerLocator.Find();
        if (player != null) thrower = player.GetComponent<PlayerThrow>();
    }

    void OnGUI()
    {
        if (game == null) return;
        BuildStyles();

        // Same layout at any resolution (designed for 1080 px high)
        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        if (game.State == GameManager.GameState.Playing) DrawHud(width);
        else DrawEndScreen(width);
    }

    // ------------------------------------------------------------------ In-game HUD

    private void DrawHud(float width)
    {
        // Top-left panel: objective, bottles, time
        DrawRect(new Rect(20, 20, 640, 140), new Color(0f, 0f, 0f, 0.45f));

        string objective = game.HasFile ? "Objective: reach the EXIT" : "Objective: steal the SECRET FILE";
        DrawText(new Rect(36, 28, 620, 40), objective, labelStyle, game.HasFile ? new Color(0.5f, 1f, 0.5f) : Color.white);

        string bottles = thrower != null ? "Bottles (G): " + thrower.BottlesLeft : "";
        DrawText(new Rect(36, 70, 620, 40), bottles, labelStyle, Color.white);

        DrawText(new Rect(36, 112, 620, 40), "Time: " + game.ElapsedTime.ToString("F0") + " s", labelStyle, Color.white);

        // Top-center: alert level of the guards
        Color alertColor;
        string alert = AlertLabel(out alertColor);
        DrawText(new Rect(width / 2f - 300, 24, 600, 50), alert, centerStyle, alertColor);

        // Bottom-center: interaction prompt and messages
        DrawText(new Rect(width / 2f - 500, 860, 1000, 50), game.CurrentPrompt, centerStyle, Color.white);
        DrawText(new Rect(width / 2f - 500, 920, 1000, 50), game.CurrentMessage, centerStyle, new Color(1f, 0.9f, 0.4f));

        // Bottom-left: controls reminder
        DrawText(new Rect(20, 1030, 1400, 36),
                 "Move: W/S, turn: A/D (or arrows)  |  Shift: run  |  Ctrl: crouch  |  E: interact  |  G: throw bottle  |  V: change view",
                 hintStyle, new Color(1f, 1f, 1f, 0.8f));
    }

    private string AlertLabel(out Color color)
    {
        int worst = 0;
        foreach (GuardController guard in GuardController.All)
        {
            if (guard == null) continue;

            int level = 0;
            switch (guard.CurrentState)
            {
                case GuardController.GuardState.Chase:      level = 3; break;
                case GuardController.GuardState.Search:     level = 2; break;
                case GuardController.GuardState.Suspicious: level = 1; break;
            }
            if (level > worst) worst = level;
        }

        foreach (GuardAI guard in GuardAI.All)
        {
            if (guard != null && guard.AlertLevel > worst)
                worst = guard.AlertLevel;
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

        DrawText(new Rect(0, 280, width, 130), won ? "MISSION COMPLETE" : "YOU WERE CAUGHT",
                 titleStyle, won ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.3f, 0.3f));

        DrawText(new Rect(0, 430, width, 50), "Time: " + game.ElapsedTime.ToString("F1") + " s", centerStyle, Color.white);

        if (GUI.Button(new Rect(width / 2f - 330, 600, 300, 80), "Restart (R)", buttonStyle))
            game.Restart();

        if (GUI.Button(new Rect(width / 2f + 30, 600, 300, 80), "Quit", buttonStyle))
            game.QuitGame();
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
