using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Builds UI pieces in the style of the Design/Mockups screens: chunky Lilita One text with a navy outline,
// rounded panels with a white rim, and "3D" buttons with a darker lip underneath.
// Art lives in Resources/UI (cut from the mockups by Design/AssetScripts).
public static class UIKit
{
    public static readonly Color Navy = new Color(0.11f, 0.13f, 0.3f);
    public static readonly Color Blue = new Color(0.13f, 0.52f, 0.96f);
    public static readonly Color Cyan = new Color(0.16f, 0.74f, 0.96f);
    public static readonly Color Yellow = new Color(1f, 0.78f, 0.12f);
    public static readonly Color Green = new Color(0.2f, 0.75f, 0.25f);
    public static readonly Color Purple = new Color(0.47f, 0.25f, 0.85f);
    public static readonly Color Panel = new Color(0.84f, 0.92f, 1f);
    public static readonly Color PanelDeep = new Color(0.7f, 0.84f, 0.98f);
    public static readonly Color Grey = new Color(0.62f, 0.68f, 0.78f);

    static Font font;
    static Sprite roundRect;

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.Load<Font>("UI/Fonts/LilitaOne-Regular");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Sprite Sprite(string name) => Resources.Load<Sprite>("UI/" + name);

    static Sprite RoundRectSprite => roundRect != null ? roundRect : (roundRect = Sprite("round_rect"));

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Rounded rectangle; radius is in canvas units (the sprite has a 40 px corner at 100 px per unit).
    public static Image Round(Transform parent, string name, Vector2 position, Vector2 size, Color color, float radius = 32f, Vector2? anchor = null)
    {
        RectTransform rt = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), position, size);
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = RoundRectSprite;
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 40f / Mathf.Max(4f, radius);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // Panel with a white rim and a soft dark drop shadow.
    public static RectTransform Card(Transform parent, string name, Vector2 position, Vector2 size, Color fill, float radius = 44f)
    {
        Round(parent, name + "_Shadow", position + new Vector2(0f, -12f), size + new Vector2(16f, 16f), new Color(0f, 0f, 0.15f, 0.35f), radius + 8f);
        Image rim = Round(parent, name, position, size + new Vector2(16f, 16f), Color.white, radius + 8f);
        rim.raycastTarget = true;   // swallows taps so they never reach the game
        Image face = Round(rim.transform, "Face", Vector2.zero, size, fill, radius);
        return (RectTransform)face.transform;
    }

    public static Image Picture(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, Vector2? anchor = null)
    {
        RectTransform rt = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), position, size);
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    public static Text Label(Transform parent, string name, string text, int size, Color color, Vector2 position, Vector2 box,
        TextAnchor alignment = TextAnchor.MiddleCenter, Vector2? anchor = null, float outline = 4f, Color? outlineColor = null)
    {
        RectTransform rt = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), position, box);
        Text label = rt.gameObject.AddComponent<Text>();
        label.font = Font;
        label.text = text;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        if (outline > 0f)
        {
            Outline stroke = rt.gameObject.AddComponent<Outline>();
            stroke.effectColor = outlineColor ?? Navy;
            stroke.effectDistance = new Vector2(outline, -outline);
            Shadow drop = rt.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0.1f, 0.45f);
            drop.effectDistance = new Vector2(0f, -outline * 1.6f);
        }
        return label;
    }

    // Chunky button: white rim, darker lip below, coloured face, outlined label. Returns the Button.
    public static Button Button(Transform parent, string name, string text, Vector2 position, Vector2 size, Color face,
        UnityAction onClick, int fontSize = 56, Color? textColor = null, Vector2? anchor = null)
    {
        RectTransform root = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), position, size + new Vector2(14f, 14f));
        float radius = Mathf.Min(size.y * 0.42f, 48f);
        Image rim = root.gameObject.AddComponent<Image>();
        rim.sprite = RoundRectSprite;
        rim.type = UnityEngine.UI.Image.Type.Sliced;
        rim.pixelsPerUnitMultiplier = 40f / (radius + 7f);
        rim.color = Color.white;
        Round(root, "Lip", new Vector2(0f, -5f), size, face * 0.72f + new Color(0f, 0f, 0f, 0.28f), radius);
        Round(root, "Face", new Vector2(0f, 3f), size - new Vector2(0f, 8f), face, radius);
        Round(root, "Shine", new Vector2(0f, size.y * 0.22f), new Vector2(size.x - 28f, size.y * 0.28f), new Color(1f, 1f, 1f, 0.18f), radius * 0.5f);
        if (!string.IsNullOrEmpty(text))
            Label(root, "Label", text, fontSize, textColor ?? Color.white, new Vector2(0f, 3f), size, TextAnchor.MiddleCenter, null, 4f);

        Button button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = rim;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.8f);
        button.colors = colors;
        button.onClick.AddListener(() => { if (AudioManager.I != null) AudioManager.I.PlayClick(); });
        if (onClick != null) button.onClick.AddListener(onClick);
        root.gameObject.AddComponent<PressScale>();
        return button;
    }

    // A whole picture used as a button (the Settings and Skins tiles cut from the mockup).
    public static Button PictureButton(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, UnityAction onClick, Vector2? anchor = null)
    {
        Image image = Picture(parent, name, sprite, position, size, anchor);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => { if (AudioManager.I != null) AudioManager.I.PlayClick(); });
        if (onClick != null) button.onClick.AddListener(onClick);
        image.gameObject.AddComponent<PressScale>();
        return button;
    }

    // Ribbon banner: coloured pill with a white rim and big outlined title text.
    public static Text Banner(Transform parent, string name, string text, Vector2 position, Vector2 size, Color color, int fontSize, Vector2? anchor = null)
    {
        Image rim = Round(parent, name, position, size + new Vector2(14f, 14f), Color.white, size.y * 0.5f + 7f, anchor);
        Round(rim.transform, "Lip", new Vector2(0f, -5f), size, color * 0.7f + new Color(0f, 0f, 0f, 0.3f), size.y * 0.5f);
        Round(rim.transform, "Face", new Vector2(0f, 3f), size - new Vector2(0f, 8f), color, size.y * 0.5f);
        return Label(rim.transform, "Text", text, fontSize, Color.white, new Vector2(0f, 4f), size, TextAnchor.MiddleCenter, null, 5f);
    }

    // On/off switch in the style of the Settings mockup. Call refresh(state) to redraw.
    public static System.Action<bool> Toggle(Transform parent, string name, Vector2 position, UnityAction onClick)
    {
        Button button = Button(parent, name, "", position, new Vector2(200f, 84f), Green, onClick);
        Image face = button.transform.Find("Face").GetComponent<Image>();
        Image lip = button.transform.Find("Lip").GetComponent<Image>();
        Text state = Label(button.transform, "State", "ON", 46, Color.white, new Vector2(-30f, 3f), new Vector2(110f, 70f));
        RectTransform knob = (RectTransform)Round(button.transform, "Knob", new Vector2(52f, 3f), new Vector2(66f, 66f), Color.white, 33f).transform;
        return on =>
        {
            Color color = on ? Green : Grey;
            face.color = color;
            lip.color = color * 0.72f + new Color(0f, 0f, 0f, 0.28f);
            state.text = on ? "ON" : "OFF";
            state.rectTransform.anchoredPosition = new Vector2(on ? -30f : 30f, 3f);
            knob.anchoredPosition = new Vector2(on ? 52f : -52f, 3f);
        };
    }
}
