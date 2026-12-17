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
        Material material = gloveRenderer.material;   // per-instance copy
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
}
