using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Game UI in the style of Design/Mockups. Put on _Managers and assign it to LevelManager.ui; it builds its own
// Canvas at runtime: splash, Main Menu and Level Select (UIManager.Menu.cs), HUD (Settings = Pause, Skins,
// level banner, KO ribbon "0/3", hint, "N HITS TO KO!" bubble, "TAP TO HIT" until the first punch of a level),
// Level Clear (stars, +KO, Next, Retry), and the Pause, Settings, Skins, Unlock Skin and Rate Us popups
// (UIManager.Panels.cs). Android Back / Esc closes the top popup, goes back from Level Select, or opens Pause.
public partial class UIManager : MonoBehaviour
{
    public static UIManager I;

    [Tooltip("Levels after which the Rate Us popup is offered, until the player rates.")]
    public int[] rateAfterLevels = { 5, 15, 30 };
    public float splashSeconds = 1.6f;

    Canvas canvas;
    CanvasScaler scaler;
    RectTransform safe;
    Text levelText, hintText, koBadgeText, hitsText;
    GameObject tapRibbon, hitsBubble;
    RectTransform[] tapRings;
    int koTarget;
    int levelLoads;   // the menu opens after the splash only if nothing (e.g. an editor test) loaded another level

    // Level Clear
    GameObject completePanel;
    RectTransform completeContent;
    Image[] starFills;
    Text completeKO, nextLabel;

    // Punch accuracy for the star rating.
    int punchesThrown, punchesLanded;
    int currentLevelNumber = 1;
    bool splashShowing;
    bool pausedBySettings;

    public bool IsPaused => pausedBySettings;
    public bool IsCompleteShown => completePanel != null && completePanel.activeSelf;

    void Awake()
    {
        if (I != null && I != this)
        {
            Debug.LogError("Only one UIManager can be active at a time.", this);
            enabled = false;
            return;
        }
        I = this;
        EnsureEventSystem();
        Build();
        if (GetComponent<GloveSkinApplier>() == null) gameObject.AddComponent<GloveSkinApplier>();
        GameEvents.PunchThrown += OnPunchThrown;
        GameEvents.PunchLanded += OnPunchLanded;
        GameEvents.LevelStarted += OnLevelStarted;
        StartCoroutine(Splash());
    }

    void OnDestroy()
    {
        GameEvents.PunchThrown -= OnPunchThrown;
        GameEvents.PunchLanded -= OnPunchLanded;
        GameEvents.LevelStarted -= OnLevelStarted;
        if (I == this)
        {
            I = null;
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        FitScaler();
        if (tapRibbon != null && tapRibbon.activeSelf)
        {
            tapRibbon.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 0.9f));
            for (int i = 0; i < tapRings.Length; i++)
            {
                float p = Mathf.Repeat(Time.unscaledTime / 1.2f + i * 0.5f, 1f);
                tapRings[i].localScale = Vector3.one * Mathf.Lerp(0.4f, 1.3f, p);
                tapRings[i].GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.9f * (1f - p));
            }
        }
        if (hitsBubble != null && hitsBubble.activeSelf)
            hitsBubble.transform.localEulerAngles = new Vector3(0f, 0f, 6f + 3f * Mathf.Sin(Time.unscaledTime * 3f));

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !splashShowing)
        {
            if (CloseTopPopup()) { }
            else if (levelSelect.activeSelf) BackToMenu();
            else if (!IsMenuShown && !IsCompleteShown) OpenPause();
        }
    }

    // ---------- API used by LevelManager ----------
    public void ShowLevel(int number)
    {
        currentLevelNumber = number;
        levelLoads++;
        GameObject level = LevelManager.I != null ? LevelManager.I.CurrentLevel : null;
        levelText.text = "LEVEL " + number;
        hintText.text = number == 1 ? "" : LevelHints.For(number, level);
        CountTargets(level, out koTarget, out int maxHits);
        hitsText.text = maxHits + " HITS\nTO KO!";
        hitsBubble.SetActive(maxHits > 1);
        tapRibbon.SetActive(true);
        hintText.gameObject.SetActive(true);
        completePanel.SetActive(false);
        if (!splashShowing && IsMenuShown) HideMenus();
        RefreshKOBadge();
        RefreshInputLock();
    }

    public void SetKO(int value, bool animate)
    {
        RefreshKOBadge();
        if (animate) StartCoroutine(Pop(koBadgeText.transform.parent, 0.18f, 0.22f));
    }

    public void ShowComplete()
    {
        CloseAllPopups();
        int stars = StarsForMisses(punchesThrown - punchesLanded);
        SaveService.RecordStars(currentLevelNumber, stars);
        bool hasNext = LevelManager.I != null && LevelManager.I.HasNextLevel;
        completeKO.text = "+" + SaveService.KO + " KO";
        nextLabel.text = hasNext ? "NEXT LEVEL" : "PLAY AGAIN";
        tapRibbon.SetActive(false);
        hitsBubble.SetActive(false);
        hintText.gameObject.SetActive(false);
        completePanel.SetActive(true);
        RefreshKOBadge();
        RefreshInputLock();
        StartCoroutine(PopIn(completeContent, 0.35f));
        StartCoroutine(RevealStars(stars));
        StartCoroutine(Confetti());
    }

    public void OnNextLevel()
    {
        if (LevelManager.I == null) return;
        if (ShouldAskForRating(currentLevelNumber))
        {
            OpenRateUs(GoToNextLevel);
            return;
        }
        GoToNextLevel();
    }

    void GoToNextLevel()
    {
        completePanel.SetActive(false);
        if (LevelManager.I.HasNextLevel) LevelManager.I.NextLevel();
        else
        {
            LevelManager.I.LoadLevel(0);
            StartCoroutine(UnlockInputAfter(0.3f));
        }
    }

    public void OnRetry()
    {
        if (LevelManager.I == null) return;
        CloseAllPopups();
        completePanel.SetActive(false);
        LevelManager.I.RetryLevel();
    }

    // Kept for callers of the Phase 4 API.
    public void Pause() => OpenPause();
    public void Resume() => ClosePause();

    public void OpenPanel(GameObject panel)
    {
        panel.SetActive(true);
        Time.timeScale = 0f;
        PunchController.InputLocked = true;
    }

    public void ClosePanel(GameObject panel)
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        RefreshInputLock();
    }

    // ---------- stats and state ----------
    void OnLevelStarted(int levelNumber, int targetCount)
    {
        punchesThrown = 0;
        punchesLanded = 0;
    }

    void OnPunchThrown()
    {
        punchesThrown++;
        if (tapRibbon != null) tapRibbon.SetActive(false);
    }

    void OnPunchLanded(Vector3 point, bool hitEnemy)
    {
        if (hitEnemy) punchesLanded++;
    }

    static int StarsForMisses(int misses) => misses <= 1 ? 3 : misses <= 4 ? 2 : 1;

    bool ShouldAskForRating(int finishedLevel)
    {
        if (SaveService.HasRated) return false;
        foreach (int level in rateAfterLevels)
            if (level == finishedLevel && PlayerPrefs.GetInt("rate_asked_" + level, 0) == 0) return true;
        return false;
    }

    void RefreshKOBadge() => koBadgeText.text = SaveService.KO + "/" + Mathf.Max(koTarget, SaveService.KO);

    // Bosses to knock out in this level (placed ones plus wave spawns) and the most punches any of them needs.
    static void CountTargets(GameObject level, out int targets, out int maxHits)
    {
        targets = 0;
        maxHits = 1;
        if (level == null) return;
        foreach (RagdollEnemy enemy in level.GetComponentsInChildren<RagdollEnemy>(true))
        {
            targets++;
            maxHits = Mathf.Max(maxHits, enemy.hitsToKO);
        }
        foreach (WaveSpawner spawner in level.GetComponentsInChildren<WaveSpawner>(true))
        {
            if (spawner.waves == null) continue;
            targets += spawner.waves.Length;
            foreach (RagdollEnemy wave in spawner.waves)
                if (wave != null) maxHits = Mathf.Max(maxHits, wave.hitsToKO);
        }
    }

    void RefreshInputLock()
    {
        PunchController.InputLocked = splashShowing || pausedBySettings || IsCompleteShown || AnyPopupOpen || IsMenuShown;
    }

    IEnumerator UnlockInputAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        RefreshInputLock();
    }

    // Layouts are made for a 1920 x 1080 canvas. Phones wider than 16:9 (e.g. 20:9) match height so popups keep
    // their full 1080 units of height; narrower screens (tablets) match width so nothing runs off the sides.
    void FitScaler()
    {
        if (scaler == null) return;
        scaler.matchWidthOrHeight = Screen.width >= Screen.height * (16f / 9f) ? 1f : 0f;
    }

    // ---------- building ----------
    void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem", typeof(EventSystem));
        es.transform.SetParent(transform, false);
        InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
        if (module.actionsAsset == null) module.AssignDefaultActions();
    }

    void Build()
    {
        GameObject canvasObject = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        FitScaler();

        safe = UIKit.Stretch("SafeArea", canvasObject.transform);
        safe.gameObject.AddComponent<SafeArea>();
        BuildHud();
        BuildComplete();
        BuildPopups();
        BuildMenus();
    }

    void BuildHud()
    {
        Vector2 topLeft = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), topRight = new Vector2(1f, 1f);
        UIKit.PictureButton(safe, "SettingsButton", UIKit.Sprite("btn_settings"), new Vector2(112f, -104f), new Vector2(172f, 166f), OpenPause, topLeft);
        UIKit.PictureButton(safe, "SkinsButton", UIKit.Sprite("btn_skins"), new Vector2(112f, -290f), new Vector2(172f, 166f), OpenSkins, topLeft);

        levelText = UIKit.Banner(safe, "LevelBanner", "LEVEL 1", new Vector2(0f, -80f), new Vector2(440f, 108f), UIKit.Blue, 74, top);
        Sparks(safe, new Vector2(-300f, -80f), false, top);
        Sparks(safe, new Vector2(300f, -80f), true, top);
        hintText = UIKit.Label(safe, "Hint", "", 40, Color.white, new Vector2(0f, -186f), new Vector2(1300f, 60f), TextAnchor.MiddleCenter, top, 3f);

        // KO badge (top right): white rim, navy tile, knocked-out boss face, red "KO" ribbon, "0/3" for this level.
        Image rim = UIKit.Round(safe, "KOBadge", new Vector2(-112f, -132f), new Vector2(190f, 236f), Color.white, 40f, topRight);
        UIKit.Round(rim.transform, "Tile", Vector2.zero, new Vector2(174f, 220f), new Color(0.13f, 0.15f, 0.24f), 34f);
        UIKit.Picture(rim.transform, "Face", UIKit.Sprite("ko_face"), new Vector2(0f, 56f), new Vector2(116f, 100f));
        Color red = new Color(0.9f, 0.13f, 0.15f);
        UIKit.Round(rim.transform, "RibbonTailL", new Vector2(-78f, -6f), new Vector2(50f, 40f), red * 0.7f + new Color(0f, 0f, 0f, 0.3f), 6f);
        UIKit.Round(rim.transform, "RibbonTailR", new Vector2(78f, -6f), new Vector2(50f, 40f), red * 0.7f + new Color(0f, 0f, 0f, 0.3f), 6f);
        Image ribbon = UIKit.Round(rim.transform, "Ribbon", new Vector2(0f, 2f), new Vector2(160f, 48f), red, 8f);
        UIKit.Label(ribbon.transform, "KO", "KO", 40, Color.white, new Vector2(0f, 1f), new Vector2(160f, 48f), TextAnchor.MiddleCenter, null, 3f, new Color(0.45f, 0.02f, 0.05f));
        koBadgeText = UIKit.Label(rim.transform, "Count", "0/1", 70, Color.white, new Vector2(0f, -66f), new Vector2(170f, 90f), TextAnchor.MiddleCenter, null, 4f);

        // "2 HITS TO KO!" speech bubble for levels with tough bosses.
        Image bubbleRim = UIKit.Round(safe, "HitsBubble", new Vector2(-470f, -330f), new Vector2(290f, 150f), Color.white, 70f, top);
        UIKit.Round(bubbleRim.transform, "Face", Vector2.zero, new Vector2(270f, 130f), red, 62f);
        RectTransform pointer = (RectTransform)UIKit.Round(bubbleRim.transform, "Tail", new Vector2(110f, -62f), new Vector2(46f, 46f), red, 6f).transform;
        pointer.localEulerAngles = new Vector3(0f, 0f, 45f);
        pointer.SetAsFirstSibling();
        hitsText = UIKit.Label(bubbleRim.transform, "Text", "2 HITS\nTO KO!", 48, UIKit.Yellow, new Vector2(0f, 2f), new Vector2(270f, 130f), TextAnchor.MiddleCenter, null, 4f);
        hitsText.lineSpacing = 0.8f;
        hitsBubble = bubbleRim.gameObject;
        hitsBubble.SetActive(false);

        // "TAP TO HIT" ribbon (bottom, left of the glove) with pulsing tap rings; hidden after the first punch.
        Text tap = UIKit.Banner(safe, "TapToHit", "TAP TO HIT", new Vector2(-160f, 190f), new Vector2(620f, 124f), UIKit.Yellow, 84, new Vector2(0.5f, 0f));
        tapRibbon = tap.transform.parent.gameObject;
        Sparks(tapRibbon.transform, new Vector2(-400f, 0f), false, null);
        Sparks(tapRibbon.transform, new Vector2(400f, 0f), true, null);
        tapRings = new RectTransform[2];
        for (int i = 0; i < tapRings.Length; i++)
        {
            Image ring = UIKit.Picture(tapRibbon.transform, "TapRing" + i, UIKit.Sprite("circle"), new Vector2(0f, -72f), new Vector2(110f, 110f));
            ring.color = new Color(1f, 1f, 1f, 0.6f);
            tapRings[i] = ring.rectTransform;
        }
    }

    // Three short yellow strokes fanning out from a banner side, like the mockup "!" bursts.
    static void Sparks(Transform parent, Vector2 position, bool right, Vector2? anchor)
    {
        RectTransform root = UIKit.Rect("Sparks", parent, anchor ?? new Vector2(0.5f, 0.5f), position, new Vector2(120f, 120f));
        float side = right ? 1f : -1f;
        float[] angles = { 35f, 0f, -35f };
        for (int i = 0; i < angles.Length; i++)
        {
            float a = angles[i] * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a) * side, Mathf.Sin(a));
            Image stroke = UIKit.Round(root, "Stroke" + i, dir * (i == 1 ? 52f : 46f), new Vector2(i == 1 ? 50f : 40f, 16f), UIKit.Yellow, 8f);
            stroke.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            Shadow edge = stroke.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.55f, 0.35f, 0f, 0.8f);
            edge.effectDistance = new Vector2(2f, -2f);
        }
    }

    void BuildComplete()
    {
        RectTransform root = UIKit.Stretch("LevelClear", canvas.transform);
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.05f, 0.2f, 0.45f);
        completePanel = root.gameObject;
        completeContent = UIKit.Rect("Content", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 1000f));

        // Burst behind the title.
        Image burstRim = UIKit.Round(completeContent, "Burst", new Vector2(0f, 110f), new Vector2(840f, 300f), Color.white, 110f);
        UIKit.Round(burstRim.transform, "Face", Vector2.zero, new Vector2(820f, 280f), UIKit.Blue, 102f);

        float[] starX = { -175f, 0f, 175f };
        float[] starY = { 270f, 300f, 270f };
        starFills = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Vector2 size = i == 1 ? new Vector2(170f, 170f) : new Vector2(140f, 140f);
            UIKit.Picture(completeContent, "StarSlot" + i, UIKit.Sprite("star_empty"), new Vector2(starX[i], starY[i]), size);
            starFills[i] = UIKit.Picture(completeContent, "Star" + i, UIKit.Sprite("star"), new Vector2(starX[i], starY[i]), size);
        }

        UIKit.Label(completeContent, "Level", "LEVEL", 100, Color.white, new Vector2(0f, 170f), new Vector2(900f, 120f), TextAnchor.MiddleCenter, null, 6f);
        UIKit.Label(completeContent, "Clear", "CLEAR!", 156, UIKit.Yellow, new Vector2(0f, 52f), new Vector2(1000f, 180f), TextAnchor.MiddleCenter, null, 8f);

        Image koRim = UIKit.Round(completeContent, "KOPill", new Vector2(0f, -125f), new Vector2(420f, 112f), Color.white, 56f);
        UIKit.Round(koRim.transform, "Face", Vector2.zero, new Vector2(404f, 96f), new Color(0.13f, 0.15f, 0.24f), 48f);
        UIKit.Picture(koRim.transform, "BossFace", UIKit.Sprite("ko_face"), new Vector2(-130f, 0f), new Vector2(96f, 84f));
        completeKO = UIKit.Label(koRim.transform, "Count", "+0 KO", 64, Color.white, new Vector2(40f, 2f), new Vector2(280f, 90f));

        Button next = UIKit.Button(completeContent, "NextButton", "NEXT LEVEL", new Vector2(0f, -275f), new Vector2(680f, 140f), UIKit.Cyan, OnNextLevel, 80);
        nextLabel = next.transform.Find("Label").GetComponent<Text>();
        UIKit.Button(completeContent, "RetryButton", "RETRY", new Vector2(0f, -420f), new Vector2(290f, 86f), UIKit.Blue, OnRetry, 46);
        completePanel.SetActive(false);
    }

    // ---------- animation ----------
    IEnumerator RevealStars(int stars)
    {
        foreach (Image star in starFills) star.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(0.3f);
        for (int i = 0; i < stars && i < starFills.Length; i++)
        {
            starFills[i].gameObject.SetActive(true);
            StartCoroutine(PopIn(starFills[i].transform, 0.3f));
            if (AudioManager.I != null) AudioManager.I.PlayClick();
            yield return new WaitForSecondsRealtime(0.22f);
        }
    }

    IEnumerator Confetti()
    {
        Color[] colors = { UIKit.Yellow, new Color(1f, 0.3f, 0.6f), UIKit.Cyan, new Color(0.4f, 0.9f, 0.3f), new Color(1f, 0.45f, 0.2f), UIKit.Purple };
        const int count = 70;
        RectTransform[] bits = new RectTransform[count];
        Vector2[] velocity = new Vector2[count];
        float[] spin = new float[count];
        for (int i = 0; i < count; i++)
        {
            bits[i] = UIKit.Rect("Confetti", completePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-900f, 900f), Random.Range(560f, 900f)), new Vector2(Random.Range(14f, 26f), Random.Range(26f, 44f)));
            Image image = bits[i].gameObject.AddComponent<Image>();
            image.color = colors[i % colors.Length];
            image.raycastTarget = false;
            velocity[i] = new Vector2(Random.Range(-80f, 80f), Random.Range(-520f, -300f));
            spin[i] = Random.Range(-360f, 360f);
            bits[i].localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        }
        for (float t = 0f; t < 3f && completePanel.activeSelf; t += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < count; i++)
            {
                bits[i].anchoredPosition += velocity[i] * Time.unscaledDeltaTime;
                bits[i].Rotate(0f, 0f, spin[i] * Time.unscaledDeltaTime);
                velocity[i].x += Mathf.Sin(t * 3f + i) * 40f * Time.unscaledDeltaTime;
            }
            yield return null;
        }
        foreach (RectTransform bit in bits) if (bit != null) Destroy(bit.gameObject);
    }

    static IEnumerator Pop(Transform t, float amount, float time)
    {
        for (float x = 0f; x < time; x += Time.unscaledDeltaTime)
        {
            t.localScale = Vector3.one * (1f + amount * Mathf.Sin(x / time * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    static IEnumerator PopIn(Transform t, float time)
    {
        for (float x = 0f; x < time; x += Time.unscaledDeltaTime)
        {
            float p = x / time;
            float back = 1f + 2.7f * Mathf.Pow(p - 1f, 3f) + 1.7f * Mathf.Pow(p - 1f, 2f); // ease-out-back
            t.localScale = Vector3.one * back;
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
