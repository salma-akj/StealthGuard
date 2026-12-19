using UnityEngine;

public class GuardLook : MonoBehaviour
{
    [Tooltip("Multiplied with the guard's texture. White = unchanged")]
    public Color tint = Color.white;

    private Color applied = Color.clear;

    void Awake()
    {
        Apply();
    }

    void Update()
    {
        if (tint != applied) Apply();
    }

    private void Apply()
    {
        applied = tint;
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Material m = r.sharedMaterial;
            if (m == null) continue;

            // URP shaders use _BaseColor, the built-in Standard shader uses _Color
            string property = m.HasProperty("_BaseColor") ? "_BaseColor"
                            : m.HasProperty("_Color") ? "_Color" : null;

            if (property == null)
            {
                Debug.LogWarning("GuardLook: material '" + m.name + "' has no colour property.");
                continue;
            }

            r.GetPropertyBlock(block);
            block.SetColor(property, m.GetColor(property) * tint);
            r.SetPropertyBlock(block);
        }
    }
}