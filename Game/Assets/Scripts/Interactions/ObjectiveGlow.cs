using UnityEngine;

// Put on the MissionFile object (next to ObjectivePickup).
// Adds a soft pulsing RED halo (a glowing sprite that always faces the camera) and a red point light,
// so the secret file is easy to spot. Nothing to create by hand: the halo is built when the game starts.
public class ObjectiveGlow : MonoBehaviour
{
    [Header("Halo")]
    public Color haloColor = new Color(1f, 0.08f, 0.08f, 1f);
    [Tooltip("Diameter of the halo in metres")]
    public float haloSize = 1.4f;
    [Range(0f, 1f)] public float minAlpha = 0.35f;
    [Range(0f, 1f)] public float maxAlpha = 0.9f;
    public float heightOffset = 0.05f;
    [Tooltip("Pulls the halo toward the camera so the desk does not cut it")]
    public float towardCamera = 0.25f;

    [Header("Red light")]
    public bool addLight = true;
    public float lightRange = 3f;
    [Tooltip("If the light looks too weak or too strong, change this (HDRP needs much bigger values)")]
    public float lightIntensity = 2f;

    [Header("Pulse")]
    public float pulseSpeed = 2.5f;
    [Range(0f, 0.5f)] public float sizePulse = 0.12f;

    private Transform halo;
    private SpriteRenderer haloRenderer;
    private Light glowLight;

    void Start()
    {
        GameObject go = new GameObject("GlowHalo");
        halo = go.transform;      // not a child: the file is scaled flat, it would squash the halo

        haloRenderer = go.AddComponent<SpriteRenderer>();
        haloRenderer.sprite = MakeGlowSprite(haloColor);
        haloRenderer.sortingOrder = 100;

        if (addLight)
        {
            glowLight = go.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = haloColor;
            glowLight.range = lightRange;
            glowLight.intensity = lightIntensity;
            glowLight.shadows = LightShadows.None;
        }
    }

    void OnEnable()
    {
        if (halo != null) halo.gameObject.SetActive(true);
    }

    // The file is deactivated when it is taken: the halo must disappear with it
    void OnDisable()
    {
        if (halo != null) halo.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (halo != null) Destroy(halo.gameObject);
    }

    void LateUpdate()
    {
        if (halo == null) return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);

        Vector3 center = transform.position + Vector3.up * heightOffset;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 toCamera = cam.transform.position - center;
            if (toCamera.sqrMagnitude > 0.0001f)
                center += toCamera.normalized * towardCamera;
            halo.rotation = cam.transform.rotation;     // always faces the player's view
        }
        halo.position = center;

        halo.localScale = Vector3.one * (haloSize * (1f + (pulse - 0.5f) * 2f * sizePulse));

        Color tint = Color.white;
        tint.a = Mathf.Lerp(minAlpha, maxAlpha, pulse);
        haloRenderer.color = tint;

        if (glowLight != null)
            glowLight.intensity = lightIntensity * Mathf.Lerp(0.6f, 1f, pulse);
    }

    // A soft round glow: opaque in the middle, fading to nothing at the edge. Exactly 1 unit wide.
    private static Sprite MakeGlowSprite(Color color)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        float center = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2f);
                texture.SetPixel(x, y, new Color(color.r, color.g, color.b, alpha));
            }
        }
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}