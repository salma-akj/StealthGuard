using UnityEngine;

// Put on the floor lamp (or on its Light). Makes the light shimmer a little and glitch now and then.
// The Light must be in Realtime mode (not Baked), otherwise it cannot change while playing.
public class LampFlicker : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Empty = the first Light found on this object or its children")]
    public Light targetLight;
    [Tooltip("Optional: the glowing bulb. Its material needs Emission enabled")]
    public Renderer bulbRenderer;
    [ColorUsage(false, true)]
    public Color emissionColor = new Color(1.0f, 0.85f, 0.55f);

    [Header("Constant shimmer (subtle)")]
    [Range(0f, 1f)] public float shimmerAmount = 0.12f;
    public float shimmerSpeed = 5f;

    [Header("Random glitches (eerie)")]
    [Tooltip("Seconds between two glitches (min, max)")]
    public Vector2 timeBetweenGlitches = new Vector2(3f, 9f);
    [Tooltip("How long a glitch lasts (min, max)")]
    public Vector2 glitchDuration = new Vector2(0.2f, 0.6f);
    [Tooltip("1 = the light goes completely out during a glitch")]
    [Range(0f, 1f)] public float glitchDepth = 0.85f;
    public float glitchSpeed = 30f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private float baseIntensity;
    private float seed;
    private float nextGlitchTime;
    private float glitchEndTime;
    private MaterialPropertyBlock block;

    void Start()
    {
        if (targetLight == null) targetLight = GetComponentInChildren<Light>();

        if (targetLight == null)
        {
            Debug.LogWarning("LampFlicker: no Light found on '" + name + "'.");
            enabled = false;
            return;
        }

        baseIntensity = targetLight.intensity;
        seed = Random.value * 100f;
        block = new MaterialPropertyBlock();
        nextGlitchTime = Time.time + Random.Range(timeBetweenGlitches.x, timeBetweenGlitches.y);
    }

    void Update()
    {
        // 1. constant, slow shimmer
        float factor = 1f - shimmerAmount * Mathf.PerlinNoise(seed, Time.time * shimmerSpeed);

        // 2. from time to time, a short burst of fast on/off flicker
        if (Time.time >= nextGlitchTime)
        {
            glitchEndTime = Time.time + Random.Range(glitchDuration.x, glitchDuration.y);
            nextGlitchTime = glitchEndTime + Random.Range(timeBetweenGlitches.x, timeBetweenGlitches.y);
        }

        if (Time.time < glitchEndTime)
        {
            bool on = Mathf.PerlinNoise(seed + 50f, Time.time * glitchSpeed) > 0.5f;
            if (!on) factor *= 1f - glitchDepth;
        }

        targetLight.intensity = baseIntensity * factor;

        if (bulbRenderer != null)
        {
            bulbRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, emissionColor * factor);
            bulbRenderer.SetPropertyBlock(block);
        }
    }

    void OnDisable()
    {
        if (targetLight != null) targetLight.intensity = baseIntensity;
    }
}