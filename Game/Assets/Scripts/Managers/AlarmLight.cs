using UnityEngine;

public class AlarmLight : MonoBehaviour
{
    [Tooltip("Lights to change. Leave empty to use the Light on this object")]
    public Light[] lights;

    public Color alarmColor = new Color(1f, 0.1f, 0.1f);
    [Range(0f, 1f)] public float colourStrength = 0.7f;
    public float pulseSpeed = 6f;
    [Tooltip("0.3 = the intensity goes up and down by 30 %")]
    public float pulseAmount = 0.3f;
    public float fadeTime = 0.5f;
    [Tooltip("The alarm stays this long after the last guard stops chasing")]
    public float lingerTime = 1.5f;

    private Color[] baseColors;
    private float[] baseIntensities;
    private float weight;
    private float timer;

    void Start()
    {
        if (lights == null || lights.Length == 0)
        {
            Light own = GetComponent<Light>();
            lights = own != null ? new[] { own } : new Light[0];
        }

        baseColors = new Color[lights.Length];
        baseIntensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            baseColors[i] = lights[i].color;
            baseIntensities[i] = lights[i].intensity;
        }
    }

    void Update()
    {
        // Unscaled time: the lights also calm down behind the victory / defeat screen
        if (AnyGuardChasing() && Time.timeScale > 0f) timer = lingerTime;
        else timer -= Time.unscaledDeltaTime;

        weight = Mathf.MoveTowards(weight, timer > 0f ? 1f : 0f,
                                   Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeTime));

        float pulse = 1f + pulseAmount * Mathf.Sin(Time.unscaledTime * pulseSpeed) * weight;

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            lights[i].color = Color.Lerp(baseColors[i], alarmColor, colourStrength * weight);
            lights[i].intensity = baseIntensities[i] * pulse;
        }
    }

    private bool AnyGuardChasing()
    {
        foreach (GuardController guard in GuardController.All)
            if (guard.CurrentState == GuardController.GuardState.Chase) return true;

        foreach (GuardAI guard in GuardAI.All)
            if (guard.AlertLevel == 3) return true;

        return false;
    }
}