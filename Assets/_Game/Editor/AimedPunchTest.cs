using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Aimed-tap reachability test for levels 1-10. Unlike LevelSmokeTest (which delivers hits directly),
// this fires the same ray a real tap fires (PunchController: camera ray, hitMask, maxReach) at every
// collider of every boss and reports which bosses can really be punched, and what blocks the others.
// Triggered by ProjectSettings/AimedPunchTest.pending or the menu. Report: Logs/AimedPunchTest.txt.
[InitializeOnLoad]
public static class AimedPunchTest
{
    const string RunKey = "AimedPunchTest.Run";
    const string PendingFileName = "AimedPunchTest.pending";
    const int LastLevel = 10;
    const float Settle = 2.5f;

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static readonly StringBuilder report = new StringBuilder();
    static int level;          // 0-based
    static float levelStart;
    static bool loaded;
    static int savedUnlocked;
    static int problems;

    static AimedPunchTest()
    {
        if (SessionState.GetBool(RunKey, false))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
                level = -1;
            }
            else SessionState.SetBool(RunKey, false);
            return;
        }
        string pending = Path.Combine(ProjectRoot, "ProjectSettings", PendingFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(pending);
            Run();
        };
    }

    [MenuItem("Annoying Boss Punch/Test: Aimed Punch Reach (Levels 1-10)")]
    static void Run()
    {
        if (EditorApplication.isPlaying) return;
        SessionState.SetBool(RunKey, true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try { Step(); }
        catch (Exception e) { Debug.LogException(e); Finish("aborted: " + e.Message); }
    }

    static void Step()
    {
        LevelManager m = LevelManager.I;
        if (m == null || m.levels == null || m.CurrentLevel == null) return;
        if (level < 0)
        {
            report.Clear();
            report.AppendLine("Aimed punch test " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            savedUnlocked = PlayerPrefs.GetInt("highest_unlocked_level", 1);
            PlayerPrefs.SetInt("highest_unlocked_level", m.levels.Count);
            Time.timeScale = 1f;
            level = 0; loaded = false;
        }
        if (!loaded)
        {
            m.LoadLevel(level);
            levelStart = Time.time;
            loaded = true;
            return;
        }
        if (Time.time - levelStart < Settle) return;

        Probe(m, level);
        level++; loaded = false;
        if (level >= LastLevel) Finish(null);
    }

    static void Probe(LevelManager m, int index)
    {
        var punch = UnityEngine.Object.FindFirstObjectByType<PunchController>();
        Camera cam = punch != null && punch.cam != null ? punch.cam : Camera.main;
        report.AppendLine();
        report.AppendLine("== Level " + (index + 1) + "  (" + m.CurrentLevel.name + ")  cam rect " + cam.rect + "  screen " + Screen.width + "x" + Screen.height);
        ProbeInteractables(m, cam, punch);
        var enemies = m.CurrentLevel.GetComponentsInChildren<RagdollEnemy>(false);
        if (enemies.Length == 0) { report.AppendLine("  no bosses found"); problems++; }
        foreach (RagdollEnemy e in enemies)
        {
            int total = 0, reached = 0, offscreen = 0;
            var blockers = new System.Collections.Generic.Dictionary<string, int>();
            foreach (Collider c in e.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                Vector3 sp = cam.WorldToScreenPoint(c.bounds.center);
                total++;
                if (sp.z <= 0f || sp.x < 0f || sp.x > Screen.width || sp.y < 0f || sp.y > Screen.height) { offscreen++; continue; }
                Ray ray = cam.ScreenPointToRay(sp);
                if (Physics.Raycast(ray, out RaycastHit hit, punch.maxReach, punch.hitMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<RagdollEnemy>() == e) reached++;
                    else
                    {
                        string key = hit.collider.name + " (" + hit.collider.transform.root.name + ")";
                        blockers[key] = blockers.TryGetValue(key, out int n) ? n + 1 : 1;
                    }
                }
                else
                {
                    string key = "nothing (ray missed)";
                    blockers[key] = blockers.TryGetValue(key, out int n) ? n + 1 : 1;
                }
            }
            string status = reached > 0 ? "OK" : "UNREACHABLE";
            if (reached == 0) problems++;
            Vector3 p = e.transform.position;
            report.AppendLine("  " + status + "  " + e.name + " pos(" + p.x.ToString("0.0") + "," + p.y.ToString("0.0") + "," + p.z.ToString("0.0") + ")  hittable colliders " + reached + "/" + total + (offscreen > 0 ? ", offscreen " + offscreen : ""));
            if (reached < total - offscreen)
                foreach (var kv in blockers) report.AppendLine("       blocked by: " + kv.Key + " x" + kv.Value);
        }
    }

    // Buttons, shells, ice and other things the player must punch (anything IHittable that is not a boss).
    static void ProbeInteractables(LevelManager m, Camera cam, PunchController punch)
    {
        foreach (MonoBehaviour mb in m.CurrentLevel.GetComponentsInChildren<MonoBehaviour>(false))
        {
            if (mb == null || !(mb is IHittable) || mb is RagdollEnemy) continue;
            Collider col = mb.GetComponent<Collider>();
            if (col == null) col = mb.GetComponentInChildren<Collider>();
            if (col == null) { report.AppendLine("  NO COLLIDER  " + mb.name + " (" + mb.GetType().Name + ")"); problems++; continue; }
            Vector3 sp = cam.WorldToScreenPoint(col.bounds.center);
            bool onScreen = sp.z > 0f && sp.x >= 0f && sp.x <= Screen.width && sp.y >= 0f && sp.y <= Screen.height;
            string result;
            if (!onScreen) result = "OFF SCREEN at " + sp;
            else if (Physics.Raycast(cam.ScreenPointToRay(sp), out RaycastHit hit, punch.maxReach, punch.hitMask, QueryTriggerInteraction.Ignore))
                result = hit.collider == col || hit.collider.GetComponentInParent<IHittable>() == (IHittable)mb ? "OK" : "BLOCKED by " + hit.collider.name + " (" + hit.collider.transform.root.name + ")";
            else result = "ray missed";
            if (result != "OK" && !(mb is Component && mb.GetType().Name.Contains("Shell"))) problems++;
            Vector3 p = col.bounds.center;
            report.AppendLine("  " + (result == "OK" ? "OK  " : "!!  ") + mb.GetType().Name + " " + mb.name + " pos(" + p.x.ToString("0.0") + "," + p.y.ToString("0.0") + "," + p.z.ToString("0.0") + ") screen(" + sp.x.ToString("0") + "," + sp.y.ToString("0") + "): " + result);
        }
    }

    static void Finish(string error)
    {
        EditorApplication.update -= Tick;
        PlayerPrefs.SetInt("highest_unlocked_level", savedUnlocked);
        Time.timeScale = 1f;
        if (error != null) report.AppendLine("\n" + error);
        report.AppendLine("\nRESULT: " + problems + " boss(es) with no reachable collider");
        string path = Path.Combine(ProjectRoot, "Logs", "AimedPunchTest.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, report.ToString());
        Debug.Log(report.ToString());
        SessionState.SetBool(RunKey, false);
        EditorApplication.isPlaying = false;
    }
}
