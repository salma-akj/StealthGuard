using UnityEngine;


[RequireComponent(typeof(PlayerStealth))]
public class PlayerBreathing : MonoBehaviour
{
    [Tooltip("A breathing sound that can loop without a click (5-10 s of calm panting)")]
    public AudioClip breathingClip;
    [Range(0f, 1f)] public float volume = 0.6f;

    [Header("Timing")]
    [Tooltip("Seconds of running before the breathing starts")]
    public float startAfterRunning = 1f;
    public float fadeInTime = 0.6f;
    [Tooltip("Seconds to calm down after he stops running")]
    public float fadeOutTime = 2.5f;

    private PlayerStealth stealth;
    private AudioSource source;
    private float runTime;

    void Awake()
    {
        stealth = GetComponent<PlayerStealth>();

        // Own child object, so FootstepSounds never picks this AudioSource by mistake
        GameObject child = new GameObject("Breathing");
        child.transform.SetParent(transform, false);

        source = child.AddComponent<AudioSource>();
        source.clip = breathingClip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;     // 2D: the player hears it in first and third person
        source.volume = 0f;
    }

    void Update()
    {
        if (breathingClip == null) return;

        if (stealth.IsRunning) runTime += Time.deltaTime;
        else runTime = 0f;

        bool breathe = stealth.IsRunning && runTime >= startAfterRunning;
        float target = breathe ? volume : 0f;
        float time = breathe ? fadeInTime : fadeOutTime;

        source.volume = Mathf.MoveTowards(source.volume, target,
                                          volume * Time.deltaTime / Mathf.Max(0.05f, time));

        if (source.volume > 0f && !source.isPlaying) source.Play();
        else if (source.volume <= 0f && source.isPlaying) source.Pause();
    }
}