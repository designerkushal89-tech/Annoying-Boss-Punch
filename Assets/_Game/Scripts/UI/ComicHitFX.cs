using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Comic-book punch feedback on top of the game view: "POW!" / "BAM!" words at every landed punch,
// a big "K.O.!" with a white flash on each knockout, and a "COMBO x3" counter for quick hit chains.
// Creates itself in any scene that has a PunchController; needs no setup. Uses unscaled time so the
// hit-stop never freezes it, and draws under the UIManager canvas so popups stay on top.
public class ComicHitFX : MonoBehaviour
{
    static readonly string[] HitWords = { "POW!", "BAM!", "WHAM!", "BONK!", "SMACK!", "BOOM!" };
    static readonly Color[] WordColors =
    {
        new Color(1f, 0.82f, 0.12f), new Color(1f, 0.45f, 0.15f), new Color(0.3f, 0.85f, 1f), new Color(1f, 0.4f, 0.7f)
    };

    const float ComboWindow = 1.3f;

    Canvas canvas;
    RectTransform root;
    Image flash;
    RectTransform comboRoot;
    Text comboText;
    Camera cam;
    int combo;
    float lastHitTime = -10f;
    float comboShownUntil;
    int wordIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindFirstObjectByType<ComicHitFX>() != null) return;
        if (FindFirstObjectByType<PunchController>() == null) return;
        new GameObject("ComicHitFX").AddComponent<ComicHitFX>();
    }

    void Awake()
    {
        Build();
        GameEvents.PunchLanded += OnPunchLanded;
        GameEvents.EnemyKnockedOut += OnKO;
        GameEvents.LevelStarted += OnLevelStarted;
    }

    void OnDestroy()
    {
        GameEvents.PunchLanded -= OnPunchLanded;
        GameEvents.EnemyKnockedOut -= OnKO;
        GameEvents.LevelStarted -= OnLevelStarted;
    }

    void Update()
    {
        if (comboRoot == null) return;
        bool show = Time.unscaledTime < comboShownUntil && combo >= 2;
        if (comboRoot.gameObject.activeSelf != show) comboRoot.gameObject.SetActive(show);
        if (show)
        {
            float wobble = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 18f) * Mathf.Clamp01(comboShownUntil - Time.unscaledTime);
            comboRoot.localScale = Vector3.one * wobble;
        }
    }

    void OnLevelStarted(int levelNumber, int targetCount)
    {
        combo = 0;
        comboShownUntil = 0f;
    }

    void OnPunchLanded(Vector3 point, bool hitEnemy)
    {
        if (!hitEnemy) return;
        float now = Time.unscaledTime;
        combo = now - lastHitTime <= ComboWindow ? combo + 1 : 1;
        lastHitTime = now;
        SpawnSpikes(point, 1f);
        string word = HitWords[wordIndex++ % HitWords.Length];
        Color color = WordColors[Random.Range(0, WordColors.Length)];
        Spawn(word, point, color, 92, 0.75f, Random.Range(-14f, 14f));
        if (combo >= 2)
        {
            comboText.text = "COMBO x" + combo;
            comboShownUntil = now + 1.4f;
            StartCoroutine(Punch(comboRoot, 0.3f, 0.2f));
        }
    }

    void OnKO(RagdollEnemy enemy)
    {
        Vector3 point = enemy != null ? enemy.transform.position + Vector3.up * 1.6f : Vector3.zero;
        if (enemy != null && enemy.pelvis != null) point = enemy.pelvis.position + Vector3.up * 0.9f;
        Spawn("K.O.!", point, new Color(1f, 0.25f, 0.2f), 150, 1.0f, Random.Range(-8f, 8f));
        StartCoroutine(Flash());
    }

    // ---------- vector spike burst (procedural, no art needed) ----------
    static Sprite spikeSprite;

    static Sprite SpikeSprite()
    {
        if (spikeSprite != null) return spikeSprite;
        const int N = 256;
        const int Spikes = 14;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                // alternate long and short triangular spikes
                float k = Mathf.Abs(Mathf.Repeat(a * Spikes / (2f * Mathf.PI), 1f) - 0.5f) * 2f; // 0 at spike tip, 1 between
                int idx = Mathf.FloorToInt(Mathf.Repeat(a * Spikes / (2f * Mathf.PI), Spikes));
                float outer = (idx % 2 == 0 ? 0.98f : 0.62f);
                float edge = Mathf.Lerp(outer, 0.22f, k);
                px[y * N + x] = new Color(1f, 1f, 1f, r <= edge ? 1f : 0f);
            }
        tex.SetPixels(px);
        tex.Apply();
        spikeSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return spikeSprite;
    }

    void SpawnSpikes(Vector3 worldPoint, float scale)
    {
        if (root == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 screen = cam.WorldToScreenPoint(worldPoint);
        if (screen.z < 0f) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
        RectTransform rt = UIKit.Rect("Spikes", root, new Vector2(0.5f, 0.5f), local, new Vector2(360f, 360f) * scale);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpikeSprite();
        img.raycastTarget = false;
        rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        StartCoroutine(AnimateSpikes(rt, img));
    }

    IEnumerator AnimateSpikes(RectTransform rt, Image img)
    {
        const float life = 0.32f;
        for (float t = 0f; t < life && rt != null; t += Time.unscaledDeltaTime)
        {
            float p = t / life;
            rt.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.5f, 1f - (1f - p) * (1f - p));
            img.color = new Color(1f, 0.97f, 0.8f, 0.95f * (1f - p * p));
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    // ---------- effects ----------
    void Spawn(string word, Vector3 worldPoint, Color color, int size, float life, float tilt)
    {
        if (root == null) return;
        if (cam == null) cam = Camera.main;
        Vector2 local = Vector2.zero;
        if (cam != null)
        {
            Vector3 screen = cam.WorldToScreenPoint(worldPoint);
            if (screen.z < 0f) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out local);
        }
        RectTransform word_ = UIKit.Rect("Word", root, new Vector2(0.5f, 0.5f), local + new Vector2(0f, 60f), new Vector2(600f, 200f));
        Image burst = UIKit.Picture(word_, "Burst", UIKit.Sprite("star"), Vector2.zero, new Vector2(size * 2.6f, size * 2.6f));
        if (burst.sprite == null) burst.enabled = false;
        burst.color = new Color(1f, 1f, 1f, 0.95f);
        burst.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        Text label = UIKit.Label(word_, "Text", word, size, color, Vector2.zero, new Vector2(600f, 200f), TextAnchor.MiddleCenter, null, 7f);
        word_.localEulerAngles = new Vector3(0f, 0f, tilt);
        StartCoroutine(Animate(word_, burst, label, life));
    }

    IEnumerator Animate(RectTransform rt, Image burst, Text label, float life)
    {
        Vector2 start = rt.anchoredPosition;
        for (float t = 0f; t < life && rt != null; t += Time.unscaledDeltaTime)
        {
            float p = t / life;
            float pop = p < 0.18f ? Mathf.Lerp(0.2f, 1.25f, p / 0.18f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((p - 0.18f) / 0.15f));
            rt.localScale = Vector3.one * pop;
            rt.anchoredPosition = start + new Vector2(0f, 120f * p);
            float alpha = p < 0.65f ? 1f : 1f - (p - 0.65f) / 0.35f;
            label.color = new Color(label.color.r, label.color.g, label.color.b, alpha);
            burst.color = new Color(1f, 1f, 1f, 0.95f * alpha);
            burst.rectTransform.localEulerAngles += new Vector3(0f, 0f, 90f * Time.unscaledDeltaTime);
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    IEnumerator Flash()
    {
        if (flash == null) yield break;
        flash.gameObject.SetActive(true);
        for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime)
        {
            flash.color = new Color(1f, 1f, 1f, 0.45f * (1f - t / 0.22f));
            yield return null;
        }
        flash.gameObject.SetActive(false);
    }

    static IEnumerator Punch(Transform t, float amount, float time)
    {
        for (float x = 0f; x < time && t != null; x += Time.unscaledDeltaTime)
        {
            t.localScale = Vector3.one * (1f + amount * Mathf.Sin(x / time * Mathf.PI));
            yield return null;
        }
        if (t != null) t.localScale = Vector3.one;
    }

    // ---------- building ----------
    void Build()
    {
        GameObject canvasObject = new GameObject("ComicFXCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;   // UIManager's canvas is 10, so its popups cover these effects
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        root = UIKit.Stretch("Root", canvasObject.transform);

        flash = UIKit.Stretch("Flash", root).gameObject.AddComponent<Image>();
        flash.raycastTarget = false;
        flash.gameObject.SetActive(false);

        // Combo counter under the level banner.
        comboRoot = UIKit.Rect("Combo", root, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(520f, 110f));
        Image rim = UIKit.Round(comboRoot, "Rim", Vector2.zero, new Vector2(420f, 100f), Color.white, 50f);
        UIKit.Round(rim.transform, "Face", Vector2.zero, new Vector2(404f, 84f), new Color(1f, 0.38f, 0.18f), 42f);
        comboText = UIKit.Label(comboRoot, "Text", "COMBO x2", 64, Color.white, new Vector2(0f, 2f), new Vector2(420f, 100f), TextAnchor.MiddleCenter, null, 5f);
        comboRoot.gameObject.SetActive(false);
    }
}
