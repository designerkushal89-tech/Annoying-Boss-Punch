using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Enters Play mode and saves a screenshot of every UI screen to Logs/UI_*.png:
// splash, HUD, Settings, Skins, Unlock Skin, Rate Us and Level Clear. Saved progress is restored afterwards.
[InitializeOnLoad]
public static class UIScreenshotTour
{
    const string RunKey = "UIScreenshotTour.Run";
    const string PendingFileName = "UIScreenshotTour.pending";
    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    static readonly string[] SavedKeys = { "level", "ko", "total_ko", "highest_unlocked_level", "glove_skin", "rated" };
    static int step;
    static float stepStart;
    static string savedPrefs;

    static UIScreenshotTour()
    {
        if (SessionState.GetBool(RunKey, false))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                step = 0;
                stepStart = Time.realtimeSinceStartup;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            else SessionState.SetBool(RunKey, false);
            return;
        }
        string pending = Path.Combine(ProjectRoot, "ProjectSettings", PendingFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (string other in Directory.GetFiles(Path.Combine(ProjectRoot, "ProjectSettings"), "*.pending"))
                if (Path.GetFileName(other) != PendingFileName) return;   // let other queued setups run first
            File.Delete(pending);
            Run();
        };
    }

    [MenuItem("Annoying Boss Punch/Test: UI Screenshot Tour")]
    static void Run()
    {
        if (EditorApplication.isPlaying) return;
        // Remember progress so the tour can show a mid-game state and then put everything back.
        string[] values = new string[SavedKeys.Length];
        for (int i = 0; i < SavedKeys.Length; i++)
            values[i] = PlayerPrefs.HasKey(SavedKeys[i]) ? PlayerPrefs.GetInt(SavedKeys[i]).ToString() : "";
        SessionState.SetString("UIScreenshotTour.Prefs", string.Join(",", values));
        PlayerPrefs.SetInt("highest_unlocked_level", 12);
        PlayerPrefs.SetInt("level", 11);
        PlayerPrefs.SetInt("total_ko", 17);
        PlayerPrefs.Save();
        SessionState.SetBool(RunKey, true);
        EditorApplication.isPlaying = true;
    }

    static void Shot(string name)
    {
        string path = Path.Combine(ProjectRoot, "Logs", "UI_" + name + ".png");
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[UITour] shot " + name + " at step " + step);
    }

    static object Call(string method, params object[] args)
    {
        MethodInfo info = typeof(UIManager).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return info.Invoke(UIManager.I, args);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        float t = Time.realtimeSinceStartup - stepStart;
        try
        {
            switch (step)
            {
                case 0: if (UIManager.I != null && t > 2.5f) { UIManager.I.splashSeconds = 4f; UIManager.I.StartCoroutine((System.Collections.IEnumerator)Call("Splash")); Next(); } break;   // replay the splash for its shot
                case 1: if (t > 1.5f) { Shot("01_Splash"); Next(); } break;
                case 2: if (t > 4.5f) { Shot("02_HUD"); Next(); } break;
                case 3: if (t > 1.5f) { UIManager.I.OpenSettings(); Next(); } break;
                case 4: if (t > 1.2f) { Shot("03_Settings"); Next(); } break;
                case 5: if (t > 1.2f) { UIManager.I.CloseSettings(); UIManager.I.OpenSkins(); Next(); } break;
                case 6: if (t > 1.2f) { Shot("04_Skins"); Next(); } break;
                case 7: if (t > 1.2f) { Call("OnSkinTile", 9); Next(); } break;
                case 8: if (t > 1.2f) { Shot("05_UnlockSkin"); Next(); } break;
                case 9: if (t > 1.2f) { Call("CloseAllPopups"); Call("OpenRateUs", new Action(() => { })); Next(); } break;
                case 10: if (t > 1.2f) { Shot("06_RateUs"); Next(); } break;
                case 11: if (t > 1.2f) { Call("CloseAllPopups"); UIManager.I.ShowComplete(); Next(); } break;
                case 12: if (t > 1.6f) { Shot("07_LevelClear"); Next(); } break;
                case 13: if (t > 1.5f) Finish(); break;
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish();
        }
    }

    static void Next()
    {
        step++;
        stepStart = Time.realtimeSinceStartup;
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        string[] values = SessionState.GetString("UIScreenshotTour.Prefs", "").Split(',');
        for (int i = 0; i < SavedKeys.Length && i < values.Length; i++)
        {
            if (values[i].Length == 0) PlayerPrefs.DeleteKey(SavedKeys[i]);
            else PlayerPrefs.SetInt(SavedKeys[i], int.Parse(values[i]));
        }
        PlayerPrefs.Save();
        SessionState.SetBool(RunKey, false);
        File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "UIScreenshotTour.txt"), "done " + DateTime.Now.ToString("HH:mm:ss"));
        Debug.Log("UI screenshot tour finished: Logs/UI_*.png");
        EditorApplication.isPlaying = false;
    }
}
