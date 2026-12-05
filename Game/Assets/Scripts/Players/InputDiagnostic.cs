using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Attach to any GameObject (e.g. the Player), press Play, click in the Game view,
// then press W / A / S / D and watch the text at the top-left of the Game view.
public class InputDiagnostic : MonoBehaviour
{
    private int frames;
    private string legacy = "";
    private string modern = "";
    private string lastTyped = "(nothing typed yet)";

    void Update()
    {
        frames++;

#if ENABLE_LEGACY_INPUT_MANAGER
        legacy = "anyKey=" + Input.anyKey +
                 " | W=" + Input.GetKey(KeyCode.W) +
                 " | H=" + Input.GetAxisRaw("Horizontal") +
                 " | V=" + Input.GetAxisRaw("Vertical");
        if (Input.inputString.Length > 0)
            lastTyped = Input.inputString;
#else
        legacy = "legacy Input Manager is DISABLED";
#endif

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        modern = (kb == null)
            ? "Keyboard.current is NULL (no keyboard device seen)"
            : "anyKey=" + kb.anyKey.isPressed + " | W=" + kb.wKey.isPressed;
#else
        modern = "new Input System is DISABLED";
#endif
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize = 20;
        GUI.skin.label.normal.textColor = Color.yellow;

        GUI.Label(new Rect(10, 10, 1200, 30), "Update frames: " + frames + " | timeScale: " + Time.timeScale);
        GUI.Label(new Rect(10, 40, 1200, 30), "LEGACY: " + legacy);
        GUI.Label(new Rect(10, 70, 1200, 30), "NEW: " + modern);
        GUI.Label(new Rect(10, 100, 1200, 30), "Last typed: " + lastTyped);
    }
}