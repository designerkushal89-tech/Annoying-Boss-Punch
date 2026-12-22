using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Popups and the splash screen for UIManager. Popups stack; while any is open the game is paused
// (Time.timeScale 0) and punches are blocked. Layouts follow Design/Mockups 01-04 and 07; Pause is in UIManager.Menu.cs.
public partial class UIManager
{
    readonly List<GameObject> popupStack = new List<GameObject>();
    GameObject settingsPopup, skinsPopup, unlockPopup, ratePopup;
    Action<bool> soundToggle, musicToggle, memeToggle, vibrationToggle;

    // Skins
    Image previewGlove, previewTile;
    Text previewName, previewStatus;
    Button previewButton;
    Image previewButtonFace;
    int previewIndex;
    readonly List<SkinTile> skinTiles = new List<SkinTile>();

    // Unlock popup
    Image unlockGlove;
    Text unlockName, unlockLevel;

    Action afterRate;

    class SkinTile
    {
        public Image face;
        public Text label;
        public GameObject lockBadge, checkBadge;
    }

    bool AnyPopupOpen => popupStack.Count > 0;

    // ---------- popup stack ----------
    void OpenPopup(GameObject popup)
    {
        if (popupStack.Contains(popup)) return;
        popup.SetActive(true);
        popup.transform.SetAsLastSibling();
        popupStack.Add(popup);
        Time.timeScale = 0f;
        RefreshInputLock();
        Transform card = popup.transform.Find("Card");
        if (card != null) StartCoroutine(PopIn(card, 0.25f));
    }

    void ClosePopup(GameObject popup)
    {
        if (!popupStack.Remove(popup)) return;
        popup.SetActive(false);
        if (popup == settingsPopup || popup == pausePopup) pausedBySettings = popupStack.Contains(settingsPopup) || popupStack.Contains(pausePopup);
        if (popupStack.Count == 0) Time.timeScale = 1f;
        StartCoroutine(UnlockInputAfter(0.15f));
    }

    bool CloseTopPopup()
    {
        if (popupStack.Count == 0) return false;
        GameObject top = popupStack[popupStack.Count - 1];
        if (top == ratePopup) RateLater();
        else ClosePopup(top);
        return true;
    }

    void CloseAllPopups()
    {
        for (int i = popupStack.Count - 1; i >= 0; i--)
        {
            popupStack[i].SetActive(false);
        }
        pausedBySettings = false;
        popupStack.Clear();
        Time.timeScale = 1f;
    }

    // ---------- Settings ----------
    public void OpenSettings()
    {
        if (IsCompleteShown || splashShowing) return;
        pausedBySettings = true;
        soundToggle(SaveService.GetToggle("sound"));
        musicToggle(SaveService.GetToggle("music"));
        memeToggle(SaveService.GetToggle("meme"));
        vibrationToggle(SaveService.GetToggle("vibration"));
        OpenPopup(settingsPopup);
    }

    public void CloseSettings() => ClosePopup(settingsPopup);

    void Toggle(string key, Action<bool> redraw)
    {
        bool on = !SaveService.GetToggle(key);
        SaveService.SetToggle(key, on);
        redraw(on);
        if (key == "music" && AudioManager.I != null) AudioManager.I.RefreshMusic();
    }

    // ---------- Skins ----------
    public void OpenSkins()
    {
        if (IsCompleteShown || splashShowing) return;
        previewIndex = GloveSkins.SelectedIndex;
        RefreshSkins();
        OpenPopup(skinsPopup);
    }

    void OnSkinTile(int index)
    {
        previewIndex = index;
        if (GloveSkins.IsUnlocked(index)) GloveSkins.Select(index);
        else ShowUnlock(index);
        RefreshSkins();
    }

    void RefreshSkins()
    {
        int selected = GloveSkins.SelectedIndex;
        for (int i = 0; i < skinTiles.Count; i++)
        {
            bool unlocked = GloveSkins.IsUnlocked(i);
            SkinTile tile = skinTiles[i];
            tile.face.color = i == selected ? UIKit.Yellow : (i == previewIndex ? UIKit.PanelDeep : UIKit.Panel);
            tile.label.text = unlocked ? GloveSkins.All[i].name : "LVL " + GloveSkins.All[i].unlockLevel;
            tile.lockBadge.SetActive(!unlocked);
            tile.checkBadge.SetActive(i == selected);
        }
        GloveSkins.Skin skin = GloveSkins.All[previewIndex];
        previewGlove.sprite = GloveSkins.Icon(previewIndex);
        previewName.text = skin.name + " GLOVE";
        bool previewUnlocked = GloveSkins.IsUnlocked(previewIndex);
        if (previewIndex == selected) { previewStatus.text = "SELECTED"; previewButtonFace.color = UIKit.Green; }
        else if (previewUnlocked) { previewStatus.text = "SELECT"; previewButtonFace.color = UIKit.Blue; }
        else { previewStatus.text = "LVL " + skin.unlockLevel; previewButtonFace.color = UIKit.Grey; }
    }

    void OnPreviewButton()
    {
        if (GloveSkins.IsUnlocked(previewIndex)) GloveSkins.Select(previewIndex);
        else ShowUnlock(previewIndex);
        RefreshSkins();
    }

    void ShowUnlock(int index)
    {
        unlockGlove.sprite = GloveSkins.Icon(index);
        unlockName.text = GloveSkins.All[index].name + " GLOVE";
        unlockLevel.text = "LEVEL " + GloveSkins.All[index].unlockLevel;
        OpenPopup(unlockPopup);
    }

    // ---------- Rate Us ----------
    void OpenRateUs(Action then)
    {
        afterRate = then;
        PlayerPrefs.SetInt("rate_asked_" + currentLevelNumber, 1);
        PlayerPrefs.Save();
        OpenPopup(ratePopup);
    }

    void RateNow()
    {
        SaveService.HasRated = true;
        Application.OpenURL("market://details?id=" + Application.identifier);
        FinishRate();
    }

    void RateLater() => FinishRate();

    void FinishRate()
    {
        ClosePopup(ratePopup);
        Action next = afterRate;
        afterRate = null;
        next?.Invoke();
    }

    // ---------- splash ----------
    IEnumerator Splash()
    {
        splashShowing = true;
        RefreshInputLock();
        RectTransform root = UIKit.Stretch("Splash", canvas.transform);
        root.SetAsLastSibling();
        Image background = root.gameObject.AddComponent<Image>();
        background.color = new Color(0.859f, 0.914f, 0.98f);
        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
        UIKit.Picture(root, "Logo", UIKit.Sprite("logo"), new Vector2(0f, 70f), new Vector2(1060f, 818f));

        Image barRim = UIKit.Round(root, "Bar", new Vector2(0f, -440f), new Vector2(880f, 66f), Color.white, 33f);
        UIKit.Round(barRim.transform, "Track", Vector2.zero, new Vector2(860f, 46f), new Color(0.82f, 0.85f, 0.9f), 23f);
        Image fill = UIKit.Round(barRim.transform, "Fill", new Vector2(-430f, 0f), new Vector2(46f, 46f), new Color(0.1f, 0.85f, 0.92f), 23f);
        RectTransform fillRect = fill.rectTransform;
        fillRect.pivot = new Vector2(0f, 0.5f);

        for (float t = 0f; t < splashSeconds; t += Time.unscaledDeltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / splashSeconds);
            fillRect.sizeDelta = new Vector2(Mathf.Lerp(46f, 860f, p), 46f);
            yield return null;
        }
        fillRect.sizeDelta = new Vector2(860f, 46f);
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / 0.35f;
            yield return null;
        }
        Destroy(root.gameObject);
        splashShowing = false;
        if (levelLoads <= 1) ShowMainMenu();
        RefreshInputLock();
    }

    // ---------- building ----------
    void BuildPopups()
    {
        BuildSettings();
        BuildSkins();
        BuildUnlock();
        BuildRateUs();
    }

    GameObject PopupRoot(string name, out RectTransform card, Vector2 cardSize, Color fill)
    {
        RectTransform root = UIKit.Stretch(name, canvas.transform);
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.05f, 0.2f, 0.6f);
        RectTransform holder = UIKit.Rect("Card", root, new Vector2(0.5f, 0.5f), Vector2.zero, cardSize);
        card = UIKit.Card(holder, "Panel", Vector2.zero, cardSize, fill);
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    // Gold-rimmed white disc that the preview glove stands on (an ellipse, so aspect is not preserved).
    void Pedestal(Transform parent, Vector2 position)
    {
        Image rim = UIKit.Picture(parent, "Pedestal", UIKit.Sprite("circle"), position + new Vector2(0f, -12f), new Vector2(320f, 84f));
        rim.preserveAspect = false;
        rim.color = new Color(1f, 0.8f, 0.2f);
        Image top = UIKit.Picture(parent, "PedestalTop", UIKit.Sprite("circle"), position, new Vector2(300f, 70f));
        top.preserveAspect = false;
    }

    void CloseButton(RectTransform card, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        UIKit.PictureButton(card, "Close", UIKit.Sprite("close_x"), new Vector2(size.x * 0.5f - 6f, size.y * 0.5f - 6f), new Vector2(120f, 120f), onClick);
    }

    void BuildSettings()
    {
        Vector2 size = new Vector2(940f, 860f);
        settingsPopup = PopupRoot("SettingsPopup", out RectTransform card, size, UIKit.Panel);
        UIKit.Round(card, "Header", new Vector2(0f, 355f), new Vector2(940f, 150f), UIKit.Blue, 44f);
        UIKit.Round(card, "HeaderSquare", new Vector2(0f, 300f), new Vector2(940f, 40f), UIKit.Blue, 2f);
        UIKit.Label(card, "Title", "SETTINGS", 96, Color.white, new Vector2(0f, 362f), new Vector2(800f, 130f), TextAnchor.MiddleCenter, null, 6f);
        CloseButton(card, size, CloseSettings);

        soundToggle = SettingRow(card, 200f, "icon_sound", "SOUND", () => Toggle("sound", soundToggle));
        musicToggle = SettingRow(card, 75f, "icon_music", "MUSIC", () => Toggle("music", musicToggle));
        memeToggle = SettingRow(card, -50f, "icon_meme", "MEME SOUNDS", () => Toggle("meme", memeToggle));
        vibrationToggle = SettingRow(card, -175f, null, "VIBRATION", () => Toggle("vibration", vibrationToggle));

        Color line = new Color(0.6f, 0.72f, 0.9f);
        UIKit.Round(card, "LineL", new Vector2(-250f, -320f), new Vector2(260f, 6f), line, 3f);
        UIKit.Round(card, "LineR", new Vector2(250f, -320f), new Vector2(260f, 6f), line, 3f);
        UIKit.Label(card, "Version", "v" + Application.version, 48, new Color(0.35f, 0.45f, 0.62f), new Vector2(0f, -318f), new Vector2(220f, 80f), TextAnchor.MiddleCenter, null, 0f);
    }

    Action<bool> SettingRow(RectTransform card, float y, string icon, string label, UnityEngine.Events.UnityAction onClick)
    {
        Image row = UIKit.Round(card, "Row_" + label, new Vector2(0f, y), new Vector2(840f, 112f), Color.white, 36f);
        float textX = -275f;
        if (icon != null)
            UIKit.Picture(row.transform, "Icon", UIKit.Sprite(icon), new Vector2(-345f, 0f), new Vector2(100f, 86f));
        else textX = -345f;
        UIKit.Label(row.transform, "Label", label, 58, UIKit.Navy, new Vector2(textX + 230f, 2f), new Vector2(460f, 90f), TextAnchor.MiddleLeft, null, 0f);
        return UIKit.Toggle(row.transform, "Toggle", new Vector2(290f, 0f), onClick);
    }

    void BuildSkins()
    {
        Vector2 size = new Vector2(1560f, 860f);
        skinsPopup = PopupRoot("SkinsPopup", out RectTransform card, size, new Color(0.62f, 0.8f, 0.98f));
        UIKit.Banner(card, "Title", "SKINS", new Vector2(0f, 425f), new Vector2(520f, 128f), UIKit.Blue, 100);
        CloseButton(card, size, () => ClosePopup(skinsPopup));

        // Preview (left).
        Image previewRim = UIKit.Round(card, "Preview", new Vector2(-540f, 10f), new Vector2(430f, 640f), Color.white, 40f);
        previewTile = UIKit.Round(previewRim.transform, "Face", Vector2.zero, new Vector2(410f, 620f), new Color(0.32f, 0.62f, 0.95f), 34f);
        previewName = UIKit.Banner(previewRim.transform, "Name", "RED GLOVE", new Vector2(0f, 245f), new Vector2(360f, 86f), UIKit.Yellow, 50);
        Pedestal(previewRim.transform, new Vector2(0f, -128f));
        previewGlove = UIKit.Picture(previewRim.transform, "Glove", GloveSkins.Icon(0), new Vector2(0f, 40f), new Vector2(300f, 290f));
        previewButton = UIKit.Button(previewRim.transform, "Status", "SELECTED", new Vector2(0f, -240f), new Vector2(320f, 96f), UIKit.Green, OnPreviewButton, 50);
        previewButtonFace = previewButton.transform.Find("Face").GetComponent<Image>();
        previewStatus = previewButton.transform.Find("Label").GetComponent<Text>();

        // Grid (right): 5 x 2 tiles.
        skinTiles.Clear();
        for (int i = 0; i < GloveSkins.All.Length; i++)
        {
            int index = i;
            Vector2 position = new Vector2(-175f + (i % 5) * 195f, i < 5 ? 175f : -65f);
            RectTransform root = UIKit.Rect("Tile_" + GloveSkins.All[i].id, card, new Vector2(0.5f, 0.5f), position, new Vector2(176f, 214f));
            Image rim = root.gameObject.AddComponent<Image>();
            rim.sprite = UIKit.Sprite("round_rect");
            rim.type = Image.Type.Sliced;
            rim.pixelsPerUnitMultiplier = 40f / 34f;
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = rim;
            button.onClick.AddListener(() => { if (AudioManager.I != null) AudioManager.I.PlayClick(); OnSkinTile(index); });
            root.gameObject.AddComponent<PressScale>();

            SkinTile tile = new SkinTile();
            tile.face = UIKit.Round(root, "Face", Vector2.zero, new Vector2(162f, 200f), UIKit.Panel, 28f);
            UIKit.Picture(root, "Glove", GloveSkins.Icon(i), new Vector2(0f, 22f), new Vector2(140f, 135f));
            Image pill = UIKit.Round(root, "LabelPill", new Vector2(0f, -70f), new Vector2(146f, 48f), UIKit.Navy, 24f);
            tile.label = UIKit.Label(pill.transform, "Label", GloveSkins.All[i].name, 32, Color.white, new Vector2(0f, 1f), new Vector2(146f, 48f), TextAnchor.MiddleCenter, null, 0f);
            tile.lockBadge = UIKit.Picture(root, "Lock", UIKit.Sprite("lock"), new Vector2(62f, 82f), new Vector2(56f, 56f)).gameObject;
            tile.checkBadge = UIKit.Picture(root, "Check", UIKit.Sprite("check"), new Vector2(62f, 82f), new Vector2(56f, 56f)).gameObject;
            skinTiles.Add(tile);
        }

        Image info = UIKit.Round(card, "Info", new Vector2(215f, -322f), new Vector2(1070f, 112f), Color.white, 40f);
        Image dot = UIKit.Picture(info.transform, "InfoDot", UIKit.Sprite("circle"), new Vector2(-470f, 0f), new Vector2(72f, 72f));
        dot.color = UIKit.Blue;
        UIKit.Label(dot.transform, "I", "i", 54, Color.white, new Vector2(0f, 2f), new Vector2(72f, 72f), TextAnchor.MiddleCenter, null, 0f);
        UIKit.Label(info.transform, "Text", "Unlock new gloves by reaching new levels!", 44, UIKit.Navy, new Vector2(40f, 2f), new Vector2(900f, 90f), TextAnchor.MiddleCenter, null, 0f);
    }

    void BuildUnlock()
    {
        Vector2 size = new Vector2(1080f, 640f);
        unlockPopup = PopupRoot("UnlockPopup", out RectTransform card, size, new Color(0.45f, 0.72f, 0.98f));
        UIKit.Banner(card, "Title", "UNLOCK SKIN?", new Vector2(0f, 318f), new Vector2(660f, 124f), UIKit.Yellow, 84);
        CloseButton(card, size, () => ClosePopup(unlockPopup));

        Pedestal(card, new Vector2(-260f, -84f));
        unlockGlove = UIKit.Picture(card, "Glove", GloveSkins.Icon(3), new Vector2(-260f, 60f), new Vector2(300f, 290f));
        unlockName = UIKit.Banner(card, "Name", "STAR GLOVE", new Vector2(-260f, -175f), new Vector2(380f, 84f), UIKit.Purple, 48);

        Image box = UIKit.Round(card, "Box", new Vector2(245f, 45f), new Vector2(470f, 300f), new Color(0.9f, 0.95f, 1f), 36f);
        UIKit.Picture(box.transform, "Lock", UIKit.Sprite("lock"), new Vector2(-155f, 55f), new Vector2(110f, 110f));
        UIKit.Label(box.transform, "UnlockAt", "Unlock at", 48, UIKit.Navy, new Vector2(60f, 88f), new Vector2(300f, 70f), TextAnchor.MiddleCenter, null, 0f);
        unlockLevel = UIKit.Label(box.transform, "Level", "LEVEL 10", 76, UIKit.Yellow, new Vector2(60f, 20f), new Vector2(320f, 90f), TextAnchor.MiddleCenter, null, 4f);
        UIKit.Round(box.transform, "Line", new Vector2(0f, -40f), new Vector2(400f, 6f), new Color(0.6f, 0.72f, 0.9f), 3f);
        UIKit.Label(box.transform, "Keep", "Keep punching to get there!", 38, UIKit.Navy, new Vector2(0f, -95f), new Vector2(440f, 70f), TextAnchor.MiddleCenter, null, 0f);

        UIKit.Button(card, "OkButton", "GOT IT", new Vector2(245f, -215f), new Vector2(380f, 112f), UIKit.Cyan, () => ClosePopup(unlockPopup), 58);
    }

    void BuildRateUs()
    {
        Vector2 size = new Vector2(1200f, 700f);
        ratePopup = PopupRoot("RateUsPopup", out RectTransform card, size, UIKit.Panel);
        UIKit.Banner(card, "Title", "RATE US", new Vector2(0f, 350f), new Vector2(600f, 130f), UIKit.Yellow, 100);
        CloseButton(card, size, RateLater);

        UIKit.Picture(card, "Boss", UIKit.Sprite("rate_boss"), new Vector2(-330f, 30f), new Vector2(390f, 378f));
        UIKit.Label(card, "Question", "Enjoying\nAnnoying Uncle Punch?", 62, UIKit.Navy, new Vector2(230f, 175f), new Vector2(660f, 170f), TextAnchor.MiddleCenter, null, 0f);
        UIKit.Label(card, "Ask", "Please take a moment to\nrate us on the store!", 40, new Color(0.25f, 0.3f, 0.45f), new Vector2(230f, 40f), new Vector2(660f, 110f), TextAnchor.MiddleCenter, null, 0f);
        Image starRow = UIKit.Round(card, "Stars", new Vector2(230f, -85f), new Vector2(600f, 120f), new Color(0.92f, 0.96f, 1f), 50f);
        for (int i = 0; i < 5; i++)
            UIKit.Picture(starRow.transform, "Star" + i, UIKit.Sprite("star"), new Vector2((i - 2) * 112f, 0f), new Vector2(104f, 104f));

        UIKit.Button(card, "LaterButton", "LATER", new Vector2(-330f, -265f), new Vector2(380f, 116f), UIKit.Cyan, RateLater, 58);
        UIKit.Button(card, "RateButton", "RATE NOW", new Vector2(230f, -265f), new Vector2(560f, 126f), UIKit.Yellow, RateNow, 64);
    }
}
