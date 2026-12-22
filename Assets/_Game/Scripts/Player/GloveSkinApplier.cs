using UnityEngine;

// Colours the player's 3D boxing glove with the selected GloveSkins entry (URP Lit or Standard material).
public class GloveSkinApplier : MonoBehaviour
{
    Renderer gloveRenderer;

    void Start()
    {
        PunchController punch = FindFirstObjectByType<PunchController>();
        if (punch != null && punch.glove != null) gloveRenderer = punch.glove.GetComponentInChildren<Renderer>();
        if (gloveRenderer == null) Debug.LogWarning("GloveSkinApplier found no glove renderer.", this);
        GloveSkins.Changed += Apply;
        Apply();
    }

    void OnDestroy() => GloveSkins.Changed -= Apply;

    void Apply()
    {
        if (gloveRenderer == null) return;
        GloveSkins.Skin skin = GloveSkins.Selected;
        Material material = SkinMaterial();
        material.color = skin.color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", skin.metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", skin.smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", skin.smoothness);
        if (material.HasProperty("_EmissionColor"))
        {
            bool glow = skin.emission.maxColorComponent > 0.01f;
            if (glow) material.EnableKeyword("_EMISSION"); else material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glow ? skin.emission : Color.black);
        }
    }

    // The boxing glove model has a white band material (Mat_GloveBand) that keeps its colour; tint the other one.
    Material SkinMaterial()
    {
        Material[] materials = gloveRenderer.materials;   // per-instance copies
        foreach (Material m in materials)
            if (!m.name.StartsWith("Mat_GloveBand")) return m;
        return materials[0];
    }
}
