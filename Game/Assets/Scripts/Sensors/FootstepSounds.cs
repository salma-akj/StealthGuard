using UnityEngine;

// Put on the PLAYER (next to NoiseEmitter). Plays a footstep sound each time NoiseEmitter says a step was taken,
// so the sound you hear and the noise the guards hear always match.
[RequireComponent(typeof(NoiseEmitter))]
public class FootstepSounds : MonoBehaviour
{
    [Header("Clips (drag several of each for variety)")]
    public AudioClip[] walkClips;
    [Tooltip("Empty = uses the walk clips")]
    public AudioClip[] runClips;
    [Tooltip("Empty = uses the walk clips")]
    public AudioClip[] crouchClips;

    [Header("Volume")]
    [Range(0f, 1f)] public float crouchVolume = 0.2f;
    [Range(0f, 1f)] public float walkVolume = 0.5f;
    [Range(0f, 1f)] public float runVolume = 0.9f;

    [Header("Variation")]
    public Vector2 pitchRange = new Vector2(0.9f, 1.1f);

    private NoiseEmitter emitter;
    private AudioSource source;
    private int lastIndex = -1;

    void Awake()
    {
        emitter = GetComponent<NoiseEmitter>();

        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;    // 2D sound: same volume in first and third person
    }

    void OnEnable()
    {
        emitter.FootstepTaken += OnFootstep;
    }

    void OnDisable()
    {
        emitter.FootstepTaken -= OnFootstep;
    }

    private void OnFootstep(NoiseEmitter.StepKind kind, float radius)
    {
        AudioClip[] pool;
        float volume;

        switch (kind)
        {
            case NoiseEmitter.StepKind.Crouch: pool = crouchClips; volume = crouchVolume; break;
            case NoiseEmitter.StepKind.Run:    pool = runClips;    volume = runVolume;    break;
            default:                           pool = walkClips;   volume = walkVolume;   break;
        }

        if (pool == null || pool.Length == 0) pool = walkClips;
        if (pool == null || pool.Length == 0) return;

        // Never play the same clip twice in a row
        int index = Random.Range(0, pool.Length);
        if (pool.Length > 1 && index == lastIndex) index = (index + 1) % pool.Length;
        lastIndex = index;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(pool[index], volume);
    }
}