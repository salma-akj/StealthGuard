using UnityEngine;

// On the bottle (added automatically by PlayerThrow). The first time it hits something, it makes a noise.
public class ThrowableBottle : MonoBehaviour
{
    public float noiseRadius = 10f;
    public float lifetime = 6f;

    [Header("Sound (set by PlayerThrow)")]
    public AudioClip[] smashClips;
    [Range(0f, 1f)] public float smashVolume = 1f;

    private bool broken;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (broken) return;
        broken = true;

        // The smash is heard by the player (3D sound at the impact point)
        if (smashClips != null && smashClips.Length > 0)
        {
            AudioClip clip = smashClips[Random.Range(0, smashClips.Length)];
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, transform.position, smashVolume);
        }

        // Noise(position, radius): the HearingSensors of the guards close enough will react
        NoiseEmitter.Emit(transform.position, noiseRadius, "bottle shattered");

        Destroy(gameObject, 0.05f);
    }
}