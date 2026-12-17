using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Production HUD. Put on _Managers and assign it to LevelManager.ui; it builds its own Canvas at runtime:
// safe-area HUD (level, KO count, pause button, hint, tap prompt), a Level Complete screen (Retry / Next)
// and a Pause screen (Resume, Retry, Sound, Vibration). Android Back / Esc toggles pause.
public class UIManager : MonoBehaviour
{
    public static UIManager I;

    [Header("Look")]
    public Color panelColor = new Color(0.1f, 0.14f, 0.22f, 0.96f);
    public Color primaryColor = new Color(0.18f, 0.72f, 0.3f);
    public Color secondaryColor = new Color(0.25f, 0.38f, 0.6f);
    public Color accentColor = new Color(1f, 0.82f, 0.15f);
    public Vector2 referenceResolution = new Vector2(1920f, 1080f);

    Font font;
    Text levelText, koText, hintText, tapText, completeTitle, completeStats, nextLabel, soundLabel, vibrationLabel;
    GameObject completePanel, pausePanel;
    RectTransform completeCard, pauseCard, pauseButton;
    bool paused;

    public bool IsPaused => paused;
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
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureEventSystem();
        Build();
        GameEvents.PunchThrown += HideTapPrompt;
    }

    void OnDestroy()
    {
        GameEvents.PunchThrown -= HideTapPrompt;
        if (I == this)
        {
            I = null;
            if (paused) Time.timeScale = 1f;
        }
    }

    void Update()
    {
        if (tapText != null && tapText.gameObject.activeSelf)
            tapText.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 0.9f));

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !IsCompleteShown)
        {
            if (paused) Resume();
            else Pause();
        }
    }

    // ---------- API used by LevelManager ----------
    public void ShowLevel(int number)
    {
        levelText.text = "LEVEL " + number;
        hintText.text = LevelHints.For(number, LevelManager.I != null ? LevelManager.I.CurrentLevel : null);
        tapText.gameObject.SetActive(number == 1);   // tutorial prompt on the first level only
        completePanel.SetActive(false);
        pauseButton.gameObject.SetActive(true);
        if (!paused) PunchController.InputLocked = false;
    }

    public void SetKO(int value, bool animate)
    {
        koText.text = "KO " + value;
        if (animate) StartCoroutine(Pop(koText.transform, 0.35f, 0.22f));
    }

    public void ShowComplete()
    {
        if (paused) Resume();
        PunchController.InputLocked = true;
        int level = LevelManager.I != null ? LevelManager.I.CurrentLevelNumber : 1;
        bool hasNext = LevelManager.I != null && LevelManager.I.HasNextLevel;
        completeTitle.text = hasNext ? "LEVEL COMPLETE!" : "ALL 50 BOSSES BEATEN!";
        completeStats.text = "KO " + SaveService.KO + "      BEST " + SaveService.GetBestKOs(level);
        nextLabel.text = hasNext ? "NEXT" : "PLAY AGAIN";
        completePanel.SetActive(true);
        pauseButton.gameObject.SetActive(false);
        tapText.gameObject.SetActive(false);
        StartCoroutine(PopIn(completeCard, 0.35f));
    }

    public void OnNextLevel()
    {
        if (LevelManager.I == null) return;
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
        if (paused) Resume();
        completePanel.SetActive(false);
        LevelManager.I.RetryLevel();
    }

    public void Pause()
    {
        if (paused || IsCompleteShown) return;
        paused = true;
        Time.timeScale = 0f;
        PunchController.InputLocked = true;
        RefreshToggleLabels();
        pausePanel.SetActive(true);
        StartCoroutine(PopIn(pauseCard, 0.2f));
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        StartCoroutine(UnlockInputAfter(0.15f));
    }

    // Kept from the original UIManager API.
    public void OpenPanel(GameObject panel)
    {
        panel.SetActive(true);
        Time.timeScale = 0f;
        PunchController.InputLocked = true;
        StartCoroutine(PopIn(panel.transform, 0.2f));
    }

    public void ClosePanel(GameObject panel)
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        PunchController.InputLocked = false;
    }

    void HideTapPrompt()
    {
        if (tapText != null) tapText.gameObject.SetActive(false);
    }

    void ToggleSetting(string key)
    {
        SaveService.SetToggle(key, !SaveService.GetToggle(key));
        RefreshToggleLabels();
    }

    void RefreshToggleLabels()
    {
        soundLabel.text = "SOUND: " + (SaveService.GetToggle("sound") ? "ON" : "OFF");
        vibrationLabel.text = "VIBRATION: " + (SaveService.GetToggle("vibration") ? "ON" : "OFF");
    }

    IEnumerator UnlockInputAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (!paused && !IsCompleteShown) PunchController.InputLocked = false;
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
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform safe = Rect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safe.gameObject.AddComponent<SafeArea>();

        // HUD
        levelText = Label(safe, "LevelText", "LEVEL 1", 64, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -28f), new Vector2(600f, 90f), Color.white);
        koText = Label(safe, "KOText", "KO 0", 64, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(400f, 90f), accentColor);
        pauseButton = MakeButton(safe, "PauseButton", "II", 52, new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(110f, 110f), secondaryColor, Pause).GetComponent<RectTransform>();
        hintText = Label(safe, "HintText", "", 44, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1700f, 80f), Color.white);
        tapText = Label(safe, "TapPrompt", "TAP A BOSS TO PUNCH!", 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1200f, 100f), accentColor);

        // Level Complete
        completePanel = Dim(canvasObject.transform, "CompletePanel");
        completeCard = Card(completePanel.transform, "Card", new Vector2(980f, 640f));
        completeTitle = Label(completeCard, "Title", "LEVEL COMPLETE!", 84, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(940f, 120f), accentColor);
        completeStats = Label(completeCard, "Stats", "KO 0", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(900f, 80f), Color.white);
        MakeButton(completeCard, "RetryButton", "RETRY", 54, new Vector2(0.5f, 0.5f), new Vector2(-220f, -150f), new Vector2(360f, 130f), secondaryColor, OnRetry);
        nextLabel = MakeButton(completeCard, "NextButton", "NEXT", 54, new Vector2(0.5f, 0.5f), new Vector2(220f, -150f), new Vector2(360f, 130f), primaryColor, OnNextLevel).GetComponentInChildren<Text>();
        completePanel.SetActive(false);

        // Pause
        pausePanel = Dim(canvasObject.transform, "PausePanel");
        pauseCard = Card(pausePanel.transform, "Card", new Vector2(820f, 800f));
        Label(pauseCard, "Title", "PAUSED", 84, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 295f), new Vector2(780f, 120f), accentColor);
        MakeButton(pauseCard, "ResumeButton", "RESUME", 52, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(520f, 115f), primaryColor, Resume);
        MakeButton(pauseCard, "RetryButton", "RETRY LEVEL", 52, new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(520f, 115f), secondaryColor, OnRetry);
        soundLabel = MakeButton(pauseCard, "SoundButton", "SOUND: ON", 48, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(520f, 115f), secondaryColor, () => ToggleSetting("sound")).GetComponentInChildren<Text>();
        vibrationLabel = MakeButton(pauseCard, "VibrationButton", "VIBRATION: ON", 48, new Vector2(0.5f, 0.5f), new Vector2(0f, -255f), new Vector2(520f, 115f), secondaryColor, () => ToggleSetting("vibration")).GetComponentInChildren<Text>();
        pausePanel.SetActive(false);
    }

    RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(anchorMin == anchorMax ? anchorMin.x : 0.5f, anchorMin == anchorMax ? anchorMin.y : 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    Text Label(Transform parent, string name, string text, int size, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 box, Color color)
    {
        RectTransform rt = Rect(name, parent, anchor, anchor, position, box);
        Text label = rt.gameObject.AddComponent<Text>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        Outline outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        outline.effectDistance = new Vector2(3f, -3f);
        return label;
    }

    GameObject MakeButton(Transform parent, string name, string text, int size, Vector2 anchor, Vector2 position, Vector2 box, Color color, UnityAction onClick)
    {
        RectTransform rt = Rect(name, parent, anchor, anchor, position, box);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        Button button = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        button.colors = colors;
        button.onClick.AddListener(() => { if (AudioManager.I != null) AudioManager.I.PlayClick(); });
        button.onClick.AddListener(onClick);
        Text label = Label(rt, "Label", text, size, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, box, Color.white);
        label.raycastTarget = false;
        return rt.gameObject;
    }

    GameObject Dim(Transform parent, string name)
    {
        RectTransform rt = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.55f);
        return rt.gameObject;
    }

    RectTransform Card(Transform parent, string name, Vector2 size)
    {
        RectTransform rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = panelColor;
        return rt;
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
