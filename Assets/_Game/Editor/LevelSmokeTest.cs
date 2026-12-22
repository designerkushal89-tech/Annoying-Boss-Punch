using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// Automatic logic smoke test for every level in PrototypeLevelList (levels load directly and the Main Menu stays closed).
// Enters Play mode in the open Prototype scene, loads each level, and per level:
//  1. watches for 2.5 s: any boss falling out of the world, and bosses never inside the camera view;
//  2. presses every button, breaks every shell, then hits every boss until it is knocked out
//     (including reinforcements as they spawn);
//  3. checks that the level reaches completion within 40 s, and records errors logged meanwhile.
// The report goes to the Console and Logs/LevelSmokeTest.txt. Saved progress is restored afterwards.
// This tests game logic, not looks: hits are delivered directly, not by aimed taps.
// For screenshots of every UI screen, use UIScreenshotTour instead.
[InitializeOnLoad]
public static class LevelSmokeTest
{
    const string RunKey = "LevelSmokeTest.Run";
    const string OnlyKey = "LevelSmokeTest.Only";   // comma list of 1-based levels for a quick check; empty = all
    const string PendingFileName = "LevelSmokeTest.pending";
    const float SettleSeconds = 2.5f;
    const float TimeoutSeconds = 40f;
    const float HitInterval = 0.25f;
    const float FellBelowY = -5f;

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    enum Phase { WaitForManager, Settle, LevelShot, PauseShot, Hitting, CompleteShot, Done }

    // Levels whose opening view is saved as Logs/Smoke_Lxx.png for a visual check.
    static readonly int[] ShotLevels = { 1, 9, 13, 14, 23, 26, 43, 49, 50 };
    static float realStart;
    static bool shotTaken;

    static Phase phase;
    static int levelIndex;
    static int levelCount;
    static float phaseStart;
    static float lastHit;
    static readonly StringBuilder report = new StringBuilder();
    static readonly List<string> levelIssues = new List<string>();
    static readonly HashSet<RagdollEnemy> seenOnScreen = new HashSet<RagdollEnemy>();
    static int failures;
    static Dictionary<string, int> savedPrefs;

    static LevelSmokeTest()
    {
        if (SessionState.GetBool(RunKey, false))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
                Application.logMessageReceived -= OnLog;
                Application.logMessageReceived += OnLog;
                phase = Phase.WaitForManager;
                phaseStart = Time.realtimeSinceStartup;
            }
            else SessionState.SetBool(RunKey, false); // left play mode without finishing
            return;
        }

        string pending = Path.Combine(ProjectRoot, "ProjectSettings", PendingFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += StartWhenOtherSetupsAreDone;
    }

    // Other queued setup scripts (ProjectSettings/*.pending) run first, so the test sees their result.
    static void StartWhenOtherSetupsAreDone()
    {
        string settings = Path.Combine(ProjectRoot, "ProjectSettings");
        string pending = Path.Combine(settings, PendingFileName);
        if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (string file in Directory.GetFiles(settings, "*.pending"))
        {
            if (Path.GetFileName(file) == PendingFileName) continue;
            EditorApplication.delayCall += StartWhenOtherSetupsAreDone;
            return;
        }
        File.Delete(pending);
        Run();
    }

    // Quick check after a change: only a few levels (first, a middle one, a late one), not all 50.
    [MenuItem("Annoying Boss Punch/Test: Quick Check (Levels 1, 13, 26)")]
    static void RunQuick()
    {
        if (EditorApplication.isPlaying) return;
        SessionState.SetString(OnlyKey, "1,13,26");
        SessionState.SetBool(RunKey, true);
        EditorApplication.isPlaying = true;
    }

    static List<int> OnlyLevels()
    {
        var list = new List<int>();
        foreach (string part in SessionState.GetString(OnlyKey, "").Split(','))
            if (int.TryParse(part.Trim(), out int n) && n >= 1 && n <= levelCount) list.Add(n - 1);
        return list;
    }

    static int NextLevelIndex(int after)
    {
        List<int> only = OnlyLevels();
        if (only.Count == 0) return after + 1 < levelCount ? after + 1 : -1;
        foreach (int i in only) if (i > after) return i;
        return -1;
    }

    [MenuItem("Annoying Boss Punch/Test: Smoke Test All Levels")]
    static void Run()
    {
        SessionState.SetString(OnlyKey, "");
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before starting the level smoke test.");
            return;
        }
        SessionState.SetBool(RunKey, true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try { Step(); }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish("Smoke test aborted: " + exception.Message);
        }
    }

    static void Step()
    {
        LevelManager manager = LevelManager.I;
        switch (phase)
        {
            case Phase.WaitForManager:
                if (manager == null || manager.levels == null || manager.CurrentLevel == null)
                {
                    if (Time.realtimeSinceStartup - phaseStart > 20f) Finish("LevelManager never started a level.");
                    return;
                }
                SaveUserPrefs(manager.levels.Count);
                levelCount = manager.levels.Count;
                report.Clear();
                report.AppendLine("Level smoke test " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " - " + levelCount + " levels");
                failures = 0;
                Time.timeScale = 2f;
                StartLevel(NextLevelIndex(-1));
                return;

            case Phase.Settle:
                WatchEnemies();
                if (Time.time - phaseStart < SettleSeconds) return;
                foreach (RagdollEnemy enemy in LevelEnemies())
                    if (!seenOnScreen.Contains(enemy)) levelIssues.Add("never on screen during the first " + SettleSeconds + " s: " + enemy.name);
                if (Array.IndexOf(ShotLevels, levelIndex + 1) >= 0)
                {
                    Shot("Smoke_L" + (levelIndex + 1).ToString("00"));
                    BeginRealWait(Phase.LevelShot);
                    return;
                }
                if (levelIndex == 1 && UIManager.I != null)
                {
                    UIManager.I.Pause();
                    BeginRealWait(Phase.PauseShot);
                    return;
                }
                phase = Phase.Hitting;
                phaseStart = Time.time;
                return;

            case Phase.LevelShot:
                // ScreenCapture writes a later frame, so hold the level still until it has.
                if (Time.realtimeSinceStartup - realStart < 1.0f) return;
                phase = Phase.Hitting;
                phaseStart = Time.time;
                return;

            case Phase.PauseShot:
                float pauseElapsed = Time.realtimeSinceStartup - realStart;
                if (!shotTaken && pauseElapsed > 0.6f) { Shot("Smoke_Pause"); shotTaken = true; }
                if (pauseElapsed < 1.8f) return;
                if (UIManager.I != null) UIManager.I.Resume();
                Time.timeScale = 2f;
                phase = Phase.Hitting;
                phaseStart = Time.time;
                return;

            case Phase.CompleteShot:
                float completeElapsed = Time.realtimeSinceStartup - realStart;
                bool shown = UIManager.I != null && UIManager.I.IsCompleteShown;
                if (!shotTaken && shown && completeElapsed > 0.5f) { Shot("Smoke_Complete"); shotTaken = true; realStart = Time.realtimeSinceStartup - 0.5f; }
                if (shotTaken ? completeElapsed < 1.8f : completeElapsed < 6f) return;
                if (!shotTaken) levelIssues.Add("Level Complete screen did not appear");
                EndLevel(true, completeSeconds);
                return;

            case Phase.Hitting:
                WatchEnemies();
                if (IsCompleting(manager))
                {
                    if (levelIndex == 0)
                    {
                        completeSeconds = Time.time - phaseStart;
                        BeginRealWait(Phase.CompleteShot);
                        return;
                    }
                    EndLevel(true, Time.time - phaseStart);
                    return;
                }
                if (Time.time - phaseStart > TimeoutSeconds)
                {
                    int left = 0;
                    foreach (RagdollEnemy enemy in LevelEnemies()) if (!enemy.IsKO) left++;
                    levelIssues.Add("did not complete in " + TimeoutSeconds + " s (bosses standing: " + left + ", pending waves: " + WaveSpawner.PendingTotal + ")");
                    EndLevel(false, TimeoutSeconds);
                    return;
                }
                if (Time.time - lastHit >= HitInterval)
                {
                    lastHit = Time.time;
                    HitEverything(manager.CurrentLevel.transform);
                }
                return;
        }
    }

    static float completeSeconds;

    static void BeginRealWait(Phase next)
    {
        phase = next;
        realStart = Time.realtimeSinceStartup;
        shotTaken = false;
    }

    static void Shot(string name)
    {
        string path = Path.Combine(ProjectRoot, "Logs", name + ".png");
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
    }

    static void StartLevel(int index)
    {
        levelIndex = index;
        levelIssues.Clear();
        seenOnScreen.Clear();
        PlayerPrefs.SetInt("highest_unlocked_level", levelCount);
        LevelManager.I.LoadLevel(index);
        if (LevelManager.I.CurrentLevelNumber != index + 1) levelIssues.Add("LoadLevel did not switch to this level");
        int bosses = 0;
        foreach (RagdollEnemy _ in LevelEnemies()) bosses++;
        if (bosses == 0) levelIssues.Add("no bosses in the level prefab");
        phase = Phase.Settle;
        phaseStart = Time.time;
        lastHit = 0f;
    }

    static void EndLevel(bool completed, float seconds)
    {
        string name = "Level " + (levelIndex + 1).ToString("00");
        if (completed && levelIssues.Count == 0)
            report.AppendLine(name + "  OK    (" + seconds.ToString("0.0") + " s)");
        else
        {
            if (!completed) failures++;
            report.AppendLine(name + (completed ? "  WARN  (" + seconds.ToString("0.0") + " s)" : "  FAIL"));
            foreach (string issue in levelIssues) report.AppendLine("    - " + issue);
        }

        int next = NextLevelIndex(levelIndex);
        if (next >= 0) StartLevel(next);
        else Finish(null);
    }

    static void Finish(string abortReason)
    {
        phase = Phase.Done;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        Time.timeScale = 1f;
        if (abortReason != null) report.AppendLine(abortReason);
        report.AppendLine(failures == 0 && abortReason == null ? "RESULT: all levels completed" : "RESULT: " + failures + " level(s) failed");
        RestoreUserPrefs();

        string text = report.ToString();
        string logPath = Path.Combine(ProjectRoot, "Logs", "LevelSmokeTest.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));
        File.WriteAllText(logPath, text);
        Debug.Log("Level smoke test finished.\n" + text);
        SessionState.SetBool(RunKey, false);
        EditorApplication.isPlaying = false;
    }

    static void HitEverything(Transform level)
    {
        RaycastHit noHit = default;
        foreach (ButtonTrigger button in level.GetComponentsInChildren<ButtonTrigger>())
            button.OnHit(noHit, Vector3.forward);
        foreach (BreakableShell shell in level.GetComponentsInChildren<BreakableShell>())
            shell.OnHit(noHit, Vector3.forward);
        foreach (RagdollEnemy enemy in LevelEnemies())
            if (!enemy.IsKO) enemy.OnHit(noHit, new Vector3(0f, 2f, 6f));
    }

    static void WatchEnemies()
    {
        Camera cam = Camera.main;
        foreach (RagdollEnemy enemy in LevelEnemies())
        {
            Vector3 p = enemy.pelvis != null ? enemy.pelvis.position : enemy.transform.position;
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z))
                AddOnce("position became NaN: " + enemy.name);
            else if (p.y < FellBelowY)
                AddOnce((enemy.IsKO ? "fell out of the world after KO: " : "fell out of the world before being hit: ") + enemy.name);

            if (cam != null && !seenOnScreen.Contains(enemy))
            {
                Vector3 v = cam.WorldToViewportPoint(p);
                if (v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f) seenOnScreen.Add(enemy);
            }
        }
    }

    static IEnumerable<RagdollEnemy> LevelEnemies()
    {
        LevelManager manager = LevelManager.I;
        if (manager == null || manager.CurrentLevel == null) yield break;
        foreach (RagdollEnemy enemy in manager.CurrentLevel.GetComponentsInChildren<RagdollEnemy>(true))
            if (enemy != null) yield return enemy;
    }

    static bool IsCompleting(LevelManager manager)
    {
        FieldInfo field = typeof(LevelManager).GetField("completing", BindingFlags.NonPublic | BindingFlags.Instance);
        return field != null && (bool)field.GetValue(manager);
    }

    static void AddOnce(string issue)
    {
        if (!levelIssues.Contains(issue)) levelIssues.Add(issue);
    }

    static void OnLog(string message, string stackTrace, LogType type)
    {
        if (phase == Phase.WaitForManager || phase == Phase.Done) return;
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            AddOnce(type + ": " + message.Split('\n')[0]);
    }

    static void SaveUserPrefs(int count)
    {
        savedPrefs = new Dictionary<string, int>();
        List<string> keys = new List<string> { "level", "ko", "highest_unlocked_level" };
        for (int i = 1; i <= count; i++) keys.Add("best_ko_level_" + i);
        foreach (string key in keys)
            if (PlayerPrefs.HasKey(key)) savedPrefs[key] = PlayerPrefs.GetInt(key);
        SessionState.SetString("LevelSmokeTest.Keys", string.Join(",", keys));
    }

    static void RestoreUserPrefs()
    {
        if (savedPrefs == null) return;
        foreach (string key in SessionState.GetString("LevelSmokeTest.Keys", "").Split(','))
        {
            if (key.Length == 0) continue;
            if (savedPrefs.TryGetValue(key, out int value)) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();
    }
}
