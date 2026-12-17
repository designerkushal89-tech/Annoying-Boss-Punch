using System;
using UnityEngine;

// The ten boxing-glove skins: icon (Resources/UI/Gloves/glove_<id>), 3D glove colour and the level that unlocks it.
public static class GloveSkins
{
    public struct Skin
    {
        public string id;
        public string name;
        public Color color;
        public int unlockLevel;
        public float metallic;
        public float smoothness;
        public Color emission;
    }

    public static readonly Skin[] All =
    {
        Make("red", "RED", new Color(0.9f, 0.1f, 0.1f), 1),
        Make("blue", "BLUE", new Color(0.1f, 0.4f, 0.95f), 2),
        Make("yellow", "YELLOW", new Color(1f, 0.8f, 0.1f), 4),
        Make("star", "STAR", new Color(0.5f, 0.2f, 0.9f), 6),
        Make("flame", "FLAME", new Color(0.12f, 0.12f, 0.14f), 8, 0f, 0.5f, new Color(0.9f, 0.3f, 0f)),
        Make("green", "GREEN", new Color(0.15f, 0.75f, 0.2f), 10),
        Make("pink", "PINK", new Color(1f, 0.4f, 0.65f), 15),
        Make("ice", "ICE", new Color(0.55f, 0.9f, 1f), 20, 0.1f, 0.9f),
        Make("gold", "GOLD", new Color(1f, 0.72f, 0.15f), 30, 0.85f, 0.8f),
        Make("shadow", "SHADOW", new Color(0.18f, 0.2f, 0.28f), 40, 0.3f, 0.7f),
    };

    const string SelectedKey = "glove_skin";

    public static event Action Changed;

    public static int SelectedIndex
    {
        get
        {
            int index = Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, All.Length - 1);
            return IsUnlocked(index) ? index : 0;
        }
    }

    public static Skin Selected => All[SelectedIndex];

    public static bool IsUnlocked(int index) => SaveService.HighestReachedLevel >= All[index].unlockLevel;

    public static void Select(int index)
    {
        if (index < 0 || index >= All.Length || !IsUnlocked(index)) return;
        PlayerPrefs.SetInt(SelectedKey, index);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static Sprite Icon(int index) => Resources.Load<Sprite>("UI/Gloves/glove_" + All[index].id);

    static Skin Make(string id, string name, Color color, int unlockLevel, float metallic = 0f, float smoothness = 0.55f, Color emission = default)
    {
        return new Skin { id = id, name = name, color = color, unlockLevel = unlockLevel, metallic = metallic, smoothness = smoothness, emission = emission };
    }
}
