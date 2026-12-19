using UnityEngine;

// ONE object in the scene (for example Managers/AudioManager).
// Plays the normal background loop, and crossfades to the chase loop as soon as ANY guard is chasing.
// Both loops stay silent when the game is won or lost.
public class MusicManager : MonoBehaviour
{
    [Header("Loops (the script loops them)")]
    public AudioClip normalMusic;
    public AudioClip chaseMusic;

    [Header("Volume")]
    [Range(0f, 1f)] public float normalVolume = 0.35f;
    [Range(0f, 1f)] public float chaseVolume = 0.6f;

    [Header("Behaviour")]
    [Tooltip("Seconds of crossfade between the two loops")]
    public float fadeTime = 1.2f;
    [Tooltip("The chase music stays this long after the last guard stops chasing (avoids flickering)")]
    public float chaseLingerTime = 3f;

    private AudioSource normalSource;
    private AudioSource chaseSource;
    private float chaseTimer;

    void Awake()
    {
        normalSource = CreateSource(normalMusic);
        chaseSource = CreateSource(chaseMusic);
    }

    void Update()
    {
        bool gameOver = GameManager.Instance != null &&
                        GameManager.Instance.State != GameManager.GameState.Playing;

        if (!gameOver && AnyGuardChasing())
            chaseTimer = chaseLingerTime;
        else
            chaseTimer -= Time.unscaledDeltaTime;     // unscaled: the game freezes (timeScale 0) at the end

        bool chaseMode = chaseTimer > 0f && chaseSource.clip != null;

        float targetNormal = gameOver || chaseMode ? 0f : normalVolume;
        float targetChase = gameOver || !chaseMode ? 0f : chaseVolume;

        float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeTime);
        normalSource.volume = Mathf.MoveTowards(normalSource.volume, targetNormal, step);
        chaseSource.volume = Mathf.MoveTowards(chaseSource.volume, targetChase, step);
    }

    private bool AnyGuardChasing()
    {
        foreach (GuardController guard in GuardController.All)
            if (guard.CurrentState == GuardController.GuardState.Chase) return true;

        foreach (GuardAI guard in GuardAI.All)
            if (guard.AlertLevel == 3) return true;

        return false;
    }

    private AudioSource CreateSource(AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;      // 2D: same volume everywhere
        source.volume = 0f;

        // Both loops play all the time (silent when not wanted), so they are always in sync
        if (clip != null) source.Play();
        return source;
    }
}