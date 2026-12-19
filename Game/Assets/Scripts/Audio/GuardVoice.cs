using UnityEngine;

[DisallowMultipleComponent]
public class GuardVoice : MonoBehaviour
{
    [Header("Grumble")]
    public AudioClip[] grumbleClips;
    [Range(0f, 1f)] public float grumbleVolume = 0.7f;
    [Tooltip("Random wait (seconds) between two grumbles")]
    public Vector2 grumbleInterval = new Vector2(8f, 18f);

    [Header("Scream (when the player is spotted)")]
    public AudioClip[] screamClips;
    [Range(0f, 1f)] public float screamVolume = 1f;
    [Tooltip("Minimum seconds between two screams")]
    public float screamCooldown = 4f;

    [Header("This guard's voice")]
    [Tooltip("Below 1 = deeper voice, above 1 = higher voice. Use a different value on each guard")]
    [Range(0.6f, 1.5f)] public float voicePitch = 1f;
    public float minDistance = 2f;
    public float maxDistance = 25f;

    private GuardController enumBrain;
    private GuardAI stateBrain;
    private AudioSource voice;

    private int lastLevel;
    private float nextGrumbleTime;
    private float nextScreamTime;
    private int lastGrumbleIndex = -1;
    private int lastScreamIndex = -1;

    void Awake()
    {
        enumBrain = GetComponent<GuardController>();
        stateBrain = GetComponent<GuardAI>();

        // Own child object, so no other script can grab this AudioSource by mistake
        GameObject child = new GameObject("Voice");
        child.transform.SetParent(transform, false);
        child.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        voice = child.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.loop = false;
        voice.spatialBlend = 1f;                       // 3D: you hear where the guard is
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = minDistance;
        voice.maxDistance = maxDistance;
    }

    void Start()
    {
        lastLevel = CurrentLevel();
        ScheduleGrumble();
    }

    void Update()
    {
        int level = CurrentLevel();

        // Just started chasing -> scream
        if (level == 3 && lastLevel != 3 && Time.time >= nextScreamTime)
        {
            Say(screamClips, screamVolume, ref lastScreamIndex);
            nextScreamTime = Time.time + screamCooldown;
            ScheduleGrumble();
        }

        // Not chasing -> grumble from time to time (never on top of another sound)
        if (level != 3 && Time.time >= nextGrumbleTime)
        {
            if (!voice.isPlaying)
                Say(grumbleClips, grumbleVolume, ref lastGrumbleIndex);
            ScheduleGrumble();
        }

        lastLevel = level;
    }

    // 0 = calm, 1 = suspicious, 2 = searching, 3 = chasing (same scale as the HUD)
    private int CurrentLevel()
    {
        if (stateBrain != null && stateBrain.enabled)
            return stateBrain.AlertLevel;

        if (enumBrain != null && enumBrain.enabled)
        {
            switch (enumBrain.CurrentState)
            {
                case GuardController.GuardState.Chase:      return 3;
                case GuardController.GuardState.Search:     return 2;
                case GuardController.GuardState.Suspicious: return 1;
            }
        }

        return 0;
    }

    private void ScheduleGrumble()
    {
        nextGrumbleTime = Time.time + Random.Range(grumbleInterval.x, grumbleInterval.y);
    }

    private void Say(AudioClip[] pool, float volume, ref int lastIndex)
    {
        if (pool == null || pool.Length == 0) return;

        // Never the same clip twice in a row
        int index = Random.Range(0, pool.Length);
        if (pool.Length > 1 && index == lastIndex) index = (index + 1) % pool.Length;
        lastIndex = index;

        if (pool[index] == null) return;

        voice.Stop();                                   // a scream cuts a grumble
        voice.clip = pool[index];
        voice.volume = volume;
        voice.pitch = voicePitch * Random.Range(0.97f, 1.03f);
        voice.Play();
    }
}