using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Put on _Managers (VisualUpgradeSetup adds it). Shows the backdrop that matches each level, following the
// level concept images in Design/Mockups/Levels: office, sky arena, rooftop, street, restroom, gym, snow camp,
// home, palace, station, party stage, sea, mountain road and desert.
// Theme 0 is the office arena (Arena_Backdrop + the scene Ground); every other theme is a root under "Themes"
// with its own large floor, so the scene Ground only keeps its collider there.
// Levels with HideSceneObjectsWhileActive (the runner track) get no backdrop at all.
public class LevelThemeController : MonoBehaviour
{
    [Serializable]
    public class Theme
    {
        public string name;
        public GameObject root;              // null for the office theme (uses officeBackdrop)
        public bool useSceneGround;          // office: show the scene Ground renderer
        public Color sky = new Color(0.55f, 0.77f, 0.98f);
        public Color ambientSky = new Color(0.8f, 0.87f, 1f);
        public Color ambientEquator = new Color(0.62f, 0.7f, 0.82f);
        public Color ambientGround = new Color(0.42f, 0.45f, 0.52f);
        public Color sun = new Color(1f, 0.97f, 0.9f);
        public float sunIntensity = 1.25f;
        public float fogStart = 30f;
        public float fogEnd = 90f;
    }

    public Theme[] themes = new Theme[0];
    [Tooltip("Theme index for each level, level 1 first. Levels past the end use theme 0.")]
    public int[] levelThemes = new int[0];
    public GameObject officeBackdrop;
    public Renderer sceneGround;
    public Light sun;
    public Camera cam;

    public int CurrentTheme { get; private set; } = -1;

    void Awake()
    {
        GameEvents.LevelStarted += OnLevelStarted;
    }

    void OnDestroy()
    {
        GameEvents.LevelStarted -= OnLevelStarted;
    }

    void OnLevelStarted(int levelNumber, int targetCount)
    {
        ApplyForLevel(levelNumber);
        // The previous level is destroyed at the end of this frame; a runner level that hid the office
        // backdrop shows it again then (HideSceneObjectsWhileActive.OnDisable), so apply once more next frame.
        if (isActiveAndEnabled) StartCoroutine(ApplyNextFrame(levelNumber));
    }

    IEnumerator ApplyNextFrame(int levelNumber)
    {
        yield return null;
        ApplyForLevel(levelNumber);
    }

    public int ThemeForLevel(int levelNumber)
    {
        int index = levelNumber - 1;
        int theme = index >= 0 && index < levelThemes.Length ? levelThemes[index] : 0;
        return theme >= 0 && theme < themes.Length ? theme : 0;
    }

    public void ApplyForLevel(int levelNumber)
    {
        bool runner = LevelManager.I != null && LevelManager.I.CurrentLevel != null &&
                      LevelManager.I.CurrentLevel.GetComponentInChildren<HideSceneObjectsWhileActive>(true) != null;
        Apply(ThemeForLevel(levelNumber), runner);
    }

    // Also used by the editor setup to render a preview of every theme.
    public void Apply(int index, bool runnerLevel = false)
    {
        if (themes.Length == 0) return;
        index = Mathf.Clamp(index, 0, themes.Length - 1);
        Theme theme = themes[index];
        CurrentTheme = index;

        for (int i = 0; i < themes.Length; i++)
            if (themes[i].root != null) themes[i].root.SetActive(!runnerLevel && i == index);
        if (officeBackdrop != null && !runnerLevel) officeBackdrop.SetActive(theme.root == null);
        if (sceneGround != null) sceneGround.enabled = theme.useSceneGround || runnerLevel;

        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.sky;
        }
        if (sun != null)
        {
            sun.color = theme.sun;
            sun.intensity = theme.sunIntensity;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = theme.ambientSky;
        RenderSettings.ambientEquatorColor = theme.ambientEquator;
        RenderSettings.ambientGroundColor = theme.ambientGround;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = theme.sky;
        RenderSettings.fogStartDistance = theme.fogStart;
        RenderSettings.fogEndDistance = theme.fogEnd;
    }
}
