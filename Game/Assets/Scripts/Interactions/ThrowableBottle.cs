using UnityEngine;

// On the bottle (added automatically by PlayerThrow). The first time it hits something, it makes a noise.
public class ThrowableBottle : MonoBehaviour
{
    public float noiseRadius = 10f;
    public float lifetime = 6f;

    private bool broken;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (broken) return;
        broken = true;

        // Noise(position, radius): the HearingSensors of the guards close enough will react
        NoiseEmitter.Emit(transform.position, noiseRadius, "bottle shattered");

        Destroy(gameObject, 0.05f);
    }
}