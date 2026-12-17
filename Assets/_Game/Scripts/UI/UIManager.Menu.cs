using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Main Menu, Level Select and the in-game Pause popup (Design/Mockups/08_Menu_LevelSelect_Pause.png).
// The menu opens after the splash and from Pause > HOME; the current level stays loaded behind it.
public partial class UIManager
{
    GameObject mainMenu, levelSelect, pausePopup;
    Action<bool> pauseSoundToggle, pauseMusicToggle;
    RectTransform levelGrid;
    Text levelsDoneText;
    RectTransform levelsDoneFill;
    readonly List<LevelTile> levelTiles = new List<LevelTile>();

    class LevelTile
    {
        public Image face, lip;
        public Text label;
        public Image[] stars;
        public GameObject lockIcon;
    }

    public bool IsMenuShown => (mainMenu != null && mainMenu.activeSelf) || (levelSelect != null && levelSelect.activeSelf);

    // ---------- Main Menu ----------
    public void ShowMainMenu()
    {
        CloseAllPopups();
        completePanel.SetActive(false);
        levelSelect.SetActive(false);
        mainMenu.SetActive(true);
        mainMenu.transform.SetAsLastSibling();
        safe.gameObject.SetActive(false);
        RefreshInputLock();
        StartCoroutine(PopIn(mainMenu.transform.Find("Safe/Buttons"), 0.3f));
    }

    public void PlayFromMenu()
    {
        HideMenus();
        StartCoroutine(UnlockInputAfter(0.2f));
    }

    void HideMenus()
    {
        mainMenu.SetActive(false);
        levelSelect.SetActive(false);
        safe.gameObject.SetActive(true);
        RefreshInputLock();
    }

    // ---------- Level Select ----------
    public void OpenLevelSelect()
    {
        RefreshLevelSelect();
        mainMenu.SetActive(false);
        levelSelect.SetActive(true);
        levelSelect.transform.SetAsLastSibling();
        StartCoroutine(PopIn(levelGrid, 0.25f));
    }

    void BackToMenu()
    {
        levelSelect.SetActive(false);
        mainMenu.SetActive(true);
    }

    int LevelCount => LevelManager.I != null && LevelManager.I.levels != null ? LevelManager.I.levels.Count : 50;

    static bool IsLevelDone(int number) => SaveService.GetStars(number) > 0 || number < SaveService.HighestReachedLevel;

    void RefreshLevelSelect()
    {
        int count = LevelCount;
        if (levelTiles.Count != count) BuildLevelTiles(count);
        int highest = SaveService.GetHighestUnlockedLevel(count);
        int done = 0;
        for (int i = 0; i < count; i++)
        {
            int number = i + 1;
            bool isDone = IsLevelDone(number);
            bool unlocked = number <= highest;
            if (isDone) done++;
            LevelTile tile = levelTiles[i];
            Color color = !unlocked ? UIKit.Grey : isDone ? UIKit.Blue : UIKit.Yellow;
            tile.face.color = color;
            tile.lip.color = color * 0.72f + new Color(0f, 0f, 0f, 0.28f);
            tile.lockIcon.SetActive(!unlocked);
            int stars = SaveService.GetStars(number);
            for (int s = 0; s < tile.stars.Length; s++)
            {
                tile.stars[s].gameObject.SetActive(unlocked);
                tile.stars[s].sprite = UIKit.Sprite(s < stars ? "star" : "star_empty");
            }
            tile.label.rectTransform.anchoredPosition = new Vector2(0f, unlocked ? 14f : 20f);
        }
        levelsDoneText.text = done + " / " + count + " LEVELS COMPLETED";
        levelsDoneFill.sizeDelta = new Vector2(Mathf.Lerp(40f, 520f, count > 0 ? (float)done / count : 0f), 34f);
    }

    void OnLevelTile(int index)
    {
        if (LevelManager.I == null || !SaveService.IsLevelUnlocked(index + 1, LevelCount))
        {
            StartCoroutine(Pop(levelTiles[index].face.transform.parent, -0.12f, 0.2f));
            return;
        }
        LevelManager.I.LoadLevel(index);   // ShowLevel hides the menus
    }

    // ---------- Pause ----------
    public void OpenPause()
    {
        if (IsCompleteShown || splashShowing || IsMenuShown) return;
        pausedBySettings = true;
        pauseSoundToggle(SaveService.GetToggle("sound"));
        pauseMusicToggle(SaveService.GetToggle("music"));
        OpenPopup(pausePopup);
    }

    public void ClosePause() => ClosePopup(pausePopup);

    void PauseHome()
    {
        CloseAllPopups();
        if (LevelManager.I != null) LevelManager.I.RetryLevel();   // fresh bosses for when PLAY is pressed
        ShowMainMenu();
    }

    // ---------- building ----------
    void BuildMenus()
    {
        BuildMainMenu();
        BuildLevelSelect();
        BuildPause();
    }

    // Chunky button with a white icon left of its label.
    static Button IconButton(Transform parent, string name, string text, string icon, Vector2 position, Vector2 size, Color color, UnityAction onClick, int fontSize)
    {
        Button button = UIKit.Button(parent, name, text, position, size, color, onClick, fontSize);
        float iconSize = size.y * 0.62f;
        Text label = button.transform.Find("Label").GetComponent<Text>();
        float textWidth = label.preferredWidth;
        float total = iconSize + 24f + textWidth;
        UIKit.Picture(button.transform, "Icon", UIKit.Sprite(icon), new Vector2(-total * 0.5f + iconSize * 0.5f, 4f), new Vector2(iconSize, iconSize));
        label.rectTransform.anchoredPosition = new Vector2(-total * 0.5f + iconSize + 24f + textWidth * 0.5f, 3f);
        return button;
    }

    void BuildMainMenu()
    {
        RectTransform root = UIKit.Stretch("MainMenu", canvas.transform);
        Image tint = root.gameObject.AddComponent<Image>();
        tint.color = new Color(0.55f, 0.78f, 1f, 0.55f);   // also blocks taps on the level behind
        mainMenu = root.gameObject;
        RectTransform area = UIKit.Stretch("Safe", root);
        area.gameObject.AddComponent<SafeArea>();

        UIKit.Picture(area, "Logo", UIKit.Sprite("logo"), new Vector2(-420f, 20f), new Vector2(1000f, 772f));
        RectTransform buttons = UIKit.Rect("Buttons", area, new Vector2(0.5f, 0.5f), new Vector2(520f, 0f), new Vector2(680f, 640f));
        IconButton(buttons, "PlayButton", "PLAY", "icon_play", new Vector2(0f, 200f), new Vector2(640f, 180f), UIKit.Cyan, PlayFromMenu, 112);
        IconButton(buttons, "LevelSelectButton", "LEVEL SELECT", "icon_grid", new Vector2(0f, 10f), new Vector2(640f, 140f), UIKit.Yellow, OpenLevelSelect, 70);
        UIKit.PictureButton(buttons, "SkinsButton", UIKit.Sprite("btn_skins"), new Vector2(-165f, -195f), new Vector2(290f, 230f), OpenSkins);
        UIKit.PictureButton(buttons, "SettingsButton", UIKit.Sprite("btn_settings"), new Vector2(165f, -195f), new Vector2(290f, 230f), OpenSettings);
        mainMenu.SetActive(false);
    }

    void BuildLevelSelect()
    {
        RectTransform root = UIKit.Stretch("LevelSelect", canvas.transform);
        Image background = root.gameObject.AddComponent<Image>();
        background.color = new Color(0.5f, 0.74f, 0.98f);
        levelSelect = root.gameObject;
        RectTransform area = UIKit.Stretch("Safe", root);
        area.gameObject.AddComponent<SafeArea>();

        Button back = UIKit.Button(area, "BackButton", "", new Vector2(110f, -95f), new Vector2(150f, 130f), UIKit.Blue, BackToMenu, 50, null, new Vector2(0f, 1f));
        UIKit.Picture(back.transform, "Icon", UIKit.Sprite("icon_back"), new Vector2(0f, 4f), new Vector2(96f, 96f));

        UIKit.Banner(area, "Title", "SELECT LEVEL", new Vector2(0f, -90f), new Vector2(720f, 120f), UIKit.Blue, 86, new Vector2(0.5f, 1f));
        UIKit.Picture(area, "StarL", UIKit.Sprite("star"), new Vector2(-450f, -90f), new Vector2(96f, 96f), new Vector2(0.5f, 1f));
        UIKit.Picture(area, "StarR", UIKit.Sprite("star"), new Vector2(450f, -90f), new Vector2(96f, 96f), new Vector2(0.5f, 1f));

        levelGrid = UIKit.Card(area, "Grid", new Vector2(0f, -20f), new Vector2(1640f, 740f), UIKit.Panel);

        Image bar = UIKit.Round(area, "Progress", new Vector2(0f, 75f), new Vector2(1300f, 96f), Color.white, 48f, new Vector2(0.5f, 0f));
        UIKit.Round(bar.transform, "Face", Vector2.zero, new Vector2(1284f, 80f), new Color(0.16f, 0.45f, 0.9f), 40f);
        UIKit.Picture(bar.transform, "Star", UIKit.Sprite("star"), new Vector2(-580f, 2f), new Vector2(72f, 72f));
        levelsDoneText = UIKit.Label(bar.transform, "Text", "0 / 50 LEVELS COMPLETED", 46, Color.white, new Vector2(-280f, 2f), new Vector2(560f, 70f), TextAnchor.MiddleCenter, null, 3f);
        Image track = UIKit.Round(bar.transform, "Track", new Vector2(320f, 0f), new Vector2(540f, 44f), new Color(0.1f, 0.16f, 0.36f), 22f);
        Image fill = UIKit.Round(track.transform, "Fill", new Vector2(-260f, 0f), new Vector2(40f, 34f), UIKit.Yellow, 17f);
        levelsDoneFill = fill.rectTransform;
        levelsDoneFill.pivot = new Vector2(0f, 0.5f);
        levelSelect.SetActive(false);
    }

    void BuildLevelTiles(int count)
    {
        foreach (Transform child in levelGrid) Destroy(child.gameObject);
        levelTiles.Clear();
        const int columns = 10;
        int rows = Mathf.CeilToInt(count / (float)columns);
        float cellX = 158f, cellY = Mathf.Min(140f, 700f / Mathf.Max(1, rows));
        for (int i = 0; i < count; i++)
        {
            int index = i;
            Vector2 position = new Vector2((i % columns - (columns - 1) * 0.5f) * cellX, ((rows - 1) * 0.5f - i / columns) * cellY);
            Button button = UIKit.Button(levelGrid, "Level" + (i + 1), (i + 1).ToString(), position, new Vector2(136f, cellY - 16f), UIKit.Blue, () => OnLevelTile(index), 58);
            LevelTile tile = new LevelTile
            {
                face = button.transform.Find("Face").GetComponent<Image>(),
                lip = button.transform.Find("Lip").GetComponent<Image>(),
                label = button.transform.Find("Label").GetComponent<Text>(),
                stars = new Image[3],
            };
            for (int s = 0; s < 3; s++)
                tile.stars[s] = UIKit.Picture(button.transform, "Star" + s, UIKit.Sprite("star"), new Vector2((s - 1) * 34f, -34f), new Vector2(36f, 36f));
            tile.lockIcon = UIKit.Picture(button.transform, "Lock", UIKit.Sprite("lock"), new Vector2(0f, -32f), new Vector2(46f, 46f)).gameObject;
            levelTiles.Add(tile);
        }
    }

    void BuildPause()
    {
        Vector2 size = new Vector2(1000f, 800f);
        pausePopup = PopupRoot("PausePopup", out RectTransform card, size, UIKit.Panel);
        UIKit.Banner(card, "Title", "PAUSED", new Vector2(0f, 395f), new Vector2(540f, 130f), UIKit.Blue, 100);
        UIKit.Picture(card, "GloveL", GloveSkins.Icon(0), new Vector2(-320f, 400f), new Vector2(150f, 140f));
        Image gloveR = UIKit.Picture(card, "GloveR", GloveSkins.Icon(0), new Vector2(320f, 400f), new Vector2(150f, 140f));
        gloveR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        CloseButton(card, size, ClosePause);

        IconButton(card, "ResumeButton", "RESUME", "icon_play", new Vector2(0f, 200f), new Vector2(640f, 124f), UIKit.Cyan, ClosePause, 70);
        IconButton(card, "RestartButton", "RESTART", "icon_restart", new Vector2(0f, 45f), new Vector2(640f, 124f), UIKit.Yellow, OnRetry, 70);
        IconButton(card, "HomeButton", "HOME", "icon_home", new Vector2(0f, -110f), new Vector2(640f, 124f), UIKit.Blue, PauseHome, 70);

        UIKit.Round(card, "Divider", new Vector2(0f, -215f), new Vector2(880f, 6f), new Color(0.6f, 0.72f, 0.9f), 3f);
        UIKit.Round(card, "Split", new Vector2(0f, -305f), new Vector2(6f, 110f), new Color(0.6f, 0.72f, 0.9f), 3f);
        pauseSoundToggle = PauseToggle(card, -250f, "icon_sound", "SOUND", () => Toggle("sound", pauseSoundToggle));
        pauseMusicToggle = PauseToggle(card, 250f, "icon_music", "MUSIC", () => Toggle("music", pauseMusicToggle));
    }

    Action<bool> PauseToggle(RectTransform card, float x, string icon, string label, UnityAction onClick)
    {
        UIKit.Picture(card, label + "Icon", UIKit.Sprite(icon), new Vector2(x - 175f, -305f), new Vector2(84f, 72f));
        UIKit.Label(card, label + "Label", label, 46, UIKit.Navy, new Vector2(x - 55f, -303f), new Vector2(160f, 70f), TextAnchor.MiddleCenter, null, 0f);
        return UIKit.Toggle(card, label + "Toggle", new Vector2(x + 130f, -305f), onClick);
    }
}
