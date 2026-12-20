using UnityEngine;

// Put on each GUARD. Listens to NoiseEmitter.Noise and tells the guard when a noise is close enough.
public class HearingSensor : MonoBehaviour
{
    [Tooltip("1 = the guard hears a noise when he is inside its radius. 0.5 = half-deaf guard")]
    public float hearingMultiplier = 1f;

    // position of the noise, distance from the guard
    public event System.Action<Vector3, float> NoiseHeard;

    void OnEnable()
    {
        NoiseEmitter.Noise += OnNoise;
    }

    void OnDisable()
    {
        NoiseEmitter.Noise -= OnNoise;
    }

    private void OnNoise(Vector3 position, float radius)
    {
        float distance = Vector3.Distance(transform.position, position);

        // A noise outside the hearing radius changes nothing
        if (distance > radius * hearingMultiplier) return;

        NoiseHeard?.Invoke(position, distance);
    }
    
}