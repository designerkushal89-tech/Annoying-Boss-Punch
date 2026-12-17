using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using K = LevelKit;

// Builds Levels 16-50 one by one from LevelKit blocks and puts them in PrototypeLevelList entries 16-50.
// Difficulty rises through more bosses, faster motion, more hits per boss and mixed mechanics.
// Every fifth level is a milestone mix; Level 49 is the runner track and Level 50 the giant final boss.
[InitializeOnLoad]
public static class Levels16To50Setup
{
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    const string LevelListPath = "Assets/_Game/Levels/PrototypeLevelList.asset";
    const string RequiredUnityVersion = "6000.3.28f1";
    const string SetupRequestFileName = "Levels16To50Setup.pending";
    const int FirstLevel = 16;
    const int LastLevel = 50;

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static string SetupRequestPath => Path.Combine(ProjectRoot, "ProjectSettings", SetupRequestFileName);
    static bool lastRunSucceeded;

    static Levels16To50Setup()
    {
        if (!File.Exists(SetupRequestPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (Application.unityVersion != RequiredUnityVersion)
            {
                Debug.LogWarning("Levels 16-50 setup is queued for Unity " + RequiredUnityVersion + "; current editor is " + Application.unityVersion + ". The request was kept.");
                return;
            }
            if (File.Exists(SetupRequestPath)) File.Delete(SetupRequestPath);
            BuildLevels();
        };
    }

    // Batch-mode entry: Unity.exe -batchmode -projectPath . -executeMethod Levels16To50Setup.RunBatch
    public static void RunBatch()
    {
        BuildLevels();
        EditorApplication.Exit(lastRunSucceeded ? 0 : 1);
    }

    [MenuItem("Annoying Boss Punch/9. Build Levels 16-50")]
    static void BuildLevels()
    {
        lastRunSucceeded = false;
        LevelList levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (levelList == null || levelList.Count < FirstLevel - 1)
        {
            EditorUtility.DisplayDialog("Levels 16-50 setup stopped", "PrototypeLevelList needs Levels 1-15 first (run menu items 6, 7 and 8).", "OK");
            return;
        }

        string backupDir = Path.Combine(ProjectRoot, "ProjectBackups", "Levels16To50_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(backupDir);
        File.Copy(Path.Combine(ProjectRoot, LevelListPath), Path.Combine(backupDir, "PrototypeLevelList.asset"), true);

        int built = 0;
        try
        {
            K.Init();
            GameObject[] current = levelList.levels;
            GameObject[] updated = new GameObject[Math.Max(current.Length, LastLevel)];
            Array.Copy(current, updated, current.Length);

            for (int n = FirstLevel; n <= LastLevel; n++)
            {
                string path = LevelFolder + "/Level_" + n.ToString("00") + ".prefab";
                string fullPath = Path.Combine(ProjectRoot, path);
                if (File.Exists(fullPath)) File.Copy(fullPath, Path.Combine(backupDir, Path.GetFileName(path)), true);

                GameObject root = Build(n);
                try
                {
                    GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                    if (saved == null) throw new InvalidOperationException("Could not save " + path);
                    updated[n - 1] = saved;
                    built++;
                    Debug.Log("Level " + n + " built: " + root.GetComponent<LevelHint>().hint);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }

            levelList.levels = updated;
            EditorUtility.SetDirty(levelList);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            lastRunSucceeded = true;
            Debug.Log("Levels 16-50 configured; PrototypeLevelList now has " + levelList.Count + " levels. Backups: " + backupDir);
            EditorUtility.DisplayDialog("Levels 16-50 ready", "All 35 levels were built and added to PrototypeLevelList (50 levels in total).", "OK");
        }
        catch (Exception exception)
        {
            if (K.LastRoot != null && !EditorUtility.IsPersistent(K.LastRoot)) UnityEngine.Object.DestroyImmediate(K.LastRoot);
            // Keep the list contiguous: only levels built before the failure are added.
            if (built > 0)
            {
                GameObject[] partial = new GameObject[FirstLevel - 1 + built];
                Array.Copy(levelList.levels, partial, FirstLevel - 1);
                for (int i = 0; i < built; i++)
                    partial[FirstLevel - 1 + i] = AssetDatabase.LoadAssetAtPath<GameObject>(LevelFolder + "/Level_" + (FirstLevel + i).ToString("00") + ".prefab");
                levelList.levels = partial;
                EditorUtility.SetDirty(levelList);
                AssetDatabase.SaveAssets();
            }
            Debug.LogError("Levels 16-50 setup stopped at Level " + (FirstLevel + built) + ".");
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Levels 16-50 setup failed", "Stopped at Level " + (FirstLevel + built) + ": " + exception.Message + "\nBackups are in " + backupDir, "OK");
        }
    }

    static Vector2 V(float x, float z) => new Vector2(x, z);

    static GameObject Build(int n)
    {
        GameObject level;
        Transform r;
        switch (n)
        {
            case 16:
                level = K.NewLevel(n, "FIVE PIPES, FASTER POPS"); r = level.transform;
                K.Pipe(r, "Boss_1", -1.7f, 1.9f, 1.0f, 1.0f);
                K.Pipe(r, "Boss_2", 0f, 1.9f, 0.9f, 1.2f);
                K.Pipe(r, "Boss_3", 1.7f, 1.9f, 1.1f, 0.9f);
                K.Pipe(r, "Boss_4", -0.85f, 3.1f, 0.9f, 1.1f);
                K.Pipe(r, "Boss_5", 0.85f, 3.1f, 1.0f, 1.3f);
                return level;
            case 17:
                level = K.NewLevel(n, "JUMPERS BEHIND ARMORED GUARDS"); r = level.transform;
                K.Trampoline(r, "Boss_1", -1.6f, 2.9f, 1.3f, 2.5f);
                K.Trampoline(r, "Boss_2", 0f, 3.1f, 1.4f, 2.9f);
                K.Trampoline(r, "Boss_3", 1.6f, 2.9f, 1.3f, 2.3f);
                K.Ground(r, "Boss_Armored_1", -0.8f, 1.9f, 2);
                K.Ground(r, "Boss_Armored_2", 0.8f, 1.9f, 2);
                return level;
            case 18:
                level = K.NewLevel(n, "FOUR KARTS, ONE BOSS IN THE MIDDLE"); r = level.transform;
                K.Karts(r, 4, 1.8f);
                K.Ground(r, "Boss_Center", 0f, 2.4f);
                return level;
            case 19:
                level = K.NewLevel(n, "ICE IN FRONT, PIPES BEHIND"); r = level.transform;
                K.IcedGround(r, "Boss_1", -1.3f, 1.9f);
                K.IcedGround(r, "Boss_2", 0f, 1.9f);
                K.IcedGround(r, "Boss_3", 1.3f, 1.9f);
                K.Pipe(r, "Boss_4", -0.75f, 3.1f, 1.1f, 1.0f);
                K.Pipe(r, "Boss_5", 0.75f, 3.1f, 1.0f, 1.2f);
                return level;
            case 20:
                level = K.NewLevel(n, "KART RACE: THE LEADER IS ARMORED"); r = level.transform;
                K.Karts(r, 5, 1.6f, 2.3f, 0.8f, 2.4f, 1);
                return level;
            case 21:
                level = K.NewLevel(n, "PLANES ABOVE, BACKUP FROM THE SKY"); r = level.transform;
                K.Plane(r, "Boss_1", 0.7f, 2.0f, 1.3f, false);
                K.Plane(r, "Boss_2", 1.7f, 3.0f, 1.0f, true);
                K.Plane(r, "Boss_3", 2.7f, 4.0f, 0.85f, false);
                K.Waves(r, "Parachute", 2, true, 0.6f, V(-1f, 2.1f), V(1f, 2.1f));
                return level;
            case 22:
                level = K.NewLevel(n, "JUMPERS WITH PHONES: TWO HITS");
                r = level.transform;
                K.Held(K.Trampoline(r, "Boss_1", -1.65f, 2.1f, 0.8f, 2.2f), true);
                K.Held(K.Trampoline(r, "Boss_2", -0.55f, 2.9f, 0.9f, 2.6f), false);
                K.Held(K.Trampoline(r, "Boss_3", 0.55f, 2.1f, 0.8f, 2.4f), true);
                K.Held(K.Trampoline(r, "Boss_4", 1.65f, 2.9f, 0.9f, 2.8f), false);
                return level;
            case 23:
            {
                level = K.NewLevel(n, "THE WALL BUTTON OPENS THE WALL"); r = level.transform;
                DoorHinge wall = K.Wall(r, "Main", -2.3f, 2.3f, 1.9f, true);
                K.Button(r, "Wall", new Vector3(2.75f, 1.05f, 1.6f), wall);
                K.Ground(r, "Boss_1", -1.7f, 2.9f);
                K.Ground(r, "Boss_2", -0.6f, 2.9f);
                K.Ground(r, "Boss_3", 0.6f, 2.9f);
                K.Ground(r, "Boss_4", 1.7f, 2.9f);
                return level;
            }
            case 24:
                level = K.NewLevel(n, "UFOS GUARD THE ARMORED BOSS"); r = level.transform;
                K.Ufo(r, "Boss_1", -1.3f, 2.1f, 0.85f, 0.9f);
                K.Ufo(r, "Boss_2", 1.3f, 2.1f, 0.85f, 1.0f);
                K.Ground(r, "Boss_Armored", 0f, 3.1f, 2);
                return level;
            case 25:
                level = K.NewLevel(n, "MILESTONE: PIPES, JUMPERS, 3-HIT BOSS"); r = level.transform;
                K.Ground(r, "Boss_Armored", 0f, 3.2f, 3, 1.2f);
                K.Trampoline(r, "Boss_Jump_1", -1.0f, 2.0f, 1.2f, 2.6f);
                K.Trampoline(r, "Boss_Jump_2", 1.0f, 2.0f, 1.2f, 2.9f);
                K.Pipe(r, "Boss_Pipe_1", -2.1f, 2.9f, 1.0f, 1.0f);
                K.Pipe(r, "Boss_Pipe_2", 2.1f, 2.9f, 1.1f, 0.9f);
                return level;
            case 26:
            {
                level = K.NewLevel(n, "EACH BUTTON DROPS ITS CRATE"); r = level.transform;
                float[] xs = { -1.6f, 0f, 1.6f };
                for (int i = 0; i < xs.Length; i++)
                {
                    DoorHinge front = K.Crate(r, "Boss_" + (i + 1), xs[i], 2.6f);
                    K.Button(r, "Crate_" + (i + 1), new Vector3(xs[i], 3.35f, 2.0f), front);
                }
                return level;
            }
            case 27:
                level = K.NewLevel(n, "WAVE RUSH: KO ALL EIGHT"); r = level.transform;
                K.Ground(r, "Boss_1", -0.8f, 2.2f);
                K.Ground(r, "Boss_2", 0.8f, 2.2f);
                K.Waves(r, "Rush", 6, false, 0.35f, V(-1.8f, 3.0f), V(1.8f, 3.0f), V(-0.6f, 3.0f), V(0.6f, 3.0f));
                return level;
            case 28:
                level = K.NewLevel(n, "ARMORED BOSSES FROZEN IN ICE"); r = level.transform;
                K.IcedGround(r, "Boss_1", -1.3f, 1.9f);
                K.IcedGround(r, "Boss_2", 0f, 1.9f);
                K.IcedGround(r, "Boss_3", 1.3f, 1.9f);
                K.IcedGround(r, "Boss_Armored_1", -0.65f, 3.1f, 2);
                K.IcedGround(r, "Boss_Armored_2", 0.65f, 3.1f, 2);
                return level;
            case 29:
                level = K.NewLevel(n, "SWAT THE FLYERS"); r = level.transform;
                K.Flyer(r, "Boss_1", -1.5f, 1.3f, 2.0f, 0.8f, 1.1f);
                K.Flyer(r, "Boss_2", 1.5f, 1.3f, 2.0f, 0.8f, 1.3f);
                K.Flyer(r, "Boss_3", -0.8f, 2.3f, 3.2f, 0.9f, 0.9f);
                K.Flyer(r, "Boss_4", 0.8f, 2.3f, 3.2f, 0.9f, 1.0f);
                K.Waves(r, "Flyers", 2, true, 0.6f, V(-0.6f, 2.0f), V(0.6f, 2.0f));
                return level;
            case 30:
                level = K.NewLevel(n, "MILESTONE: KARTS, PLANES, 3-HIT BOSS"); r = level.transform;
                K.Karts(r, 3, 1.7f);
                K.Ground(r, "Boss_Armored", 0f, 2.4f, 3);
                K.Plane(r, "Boss_Plane_1", 2.2f, 3.8f, 1.0f, false);
                K.Plane(r, "Boss_Plane_2", 3.1f, 4.4f, 0.8f, true);
                return level;
            case 31:
                level = K.NewLevel(n, "SEVEN PIPES, QUICK HANDS"); r = level.transform;
                K.Pipe(r, "Boss_1", -2.0f, 1.9f, 0.8f, 1.0f);
                K.Pipe(r, "Boss_2", -0.7f, 1.9f, 0.7f, 1.1f);
                K.Pipe(r, "Boss_3", 0.7f, 1.9f, 0.75f, 0.95f);
                K.Pipe(r, "Boss_4", 2.0f, 1.9f, 0.8f, 1.2f);
                K.Pipe(r, "Boss_5", -1.35f, 3.1f, 0.7f, 1.0f);
                K.Pipe(r, "Boss_6", 0f, 3.1f, 0.8f, 1.1f);
                K.Pipe(r, "Boss_7", 1.35f, 3.1f, 0.7f, 0.9f);
                return level;
            case 32:
            {
                level = K.NewLevel(n, "OPEN THE DOORS TO REACH THE KARTS"); r = level.transform;
                DoorHinge left = K.Wall(r, "Left", -2.3f, -0.1f, 1.9f, true);
                DoorHinge right = K.Wall(r, "Right", 0.1f, 2.3f, 1.9f, false);
                K.Button(r, "Left", new Vector3(-2.75f, 1.05f, 1.6f), left);
                K.Button(r, "Right", new Vector3(2.75f, 1.05f, 1.6f), right);
                K.Karts(r, 2, 1.2f, 1.6f, 0.3f, 2.9f);
                return level;
            }
            case 33:
                level = K.NewLevel(n, "PARACHUTE STORM: KO ALL SEVEN"); r = level.transform;
                K.Ground(r, "Boss_1", 0f, 2.6f);
                K.Waves(r, "Parachute", 6, true, 0.4f, V(-1.6f, 2.2f), V(0f, 1.9f), V(1.6f, 2.2f));
                return level;
            case 34:
                level = K.NewLevel(n, "PIPE BOSSES HOLD PHONES: TWO HITS"); r = level.transform;
                K.Held(K.Pipe(r, "Boss_1", -1.65f, 2.0f, 1.3f, 0.9f), false);
                K.Held(K.Pipe(r, "Boss_2", -0.55f, 3.0f, 1.2f, 1.0f), true);
                K.Held(K.Pipe(r, "Boss_3", 0.55f, 2.0f, 1.4f, 0.8f), false);
                K.Held(K.Pipe(r, "Boss_4", 1.65f, 3.0f, 1.3f, 1.0f), true);
                return level;
            case 35:
                level = K.NewLevel(n, "MILESTONE: THREE ARMORED JUMPERS"); r = level.transform;
                K.Trampoline(r, "Boss_Armored_1", -1.6f, 2.2f, 0.9f, 2.3f, 3);
                K.Trampoline(r, "Boss_Armored_2", 0f, 3.0f, 1.0f, 2.7f, 3);
                K.Trampoline(r, "Boss_Armored_3", 1.6f, 2.2f, 0.9f, 2.5f, 3);
                return level;
            case 36:
                level = K.NewLevel(n, "FOUR UFOS, FASTER DRIFT"); r = level.transform;
                K.Ufo(r, "Boss_1", -1.3f, 2.0f, 0.6f, 1.2f);
                K.Ufo(r, "Boss_2", 1.3f, 2.0f, 0.6f, 1.4f);
                K.Ufo(r, "Boss_3", -1.0f, 3.3f, 0.5f, 1.5f);
                K.Ufo(r, "Boss_4", 1.0f, 3.3f, 0.5f, 1.3f);
                return level;
            case 37:
                level = K.NewLevel(n, "FROZEN KART DRIVERS"); r = level.transform;
                K.Karts(r, 3, 1.4f, 2.2f, 0.75f, 2.4f, 0, true);
                return level;
            case 38:
                level = K.NewLevel(n, "AIR SHOW: FOUR PLANES"); r = level.transform;
                K.Plane(r, "Boss_1", 0.7f, 2.0f, 1.5f, false);
                K.Plane(r, "Boss_2", 1.5f, 2.7f, 1.3f, true);
                K.Plane(r, "Boss_3", 2.3f, 3.4f, 1.15f, false);
                K.Plane(r, "Boss_4", 3.1f, 4.1f, 1.0f, true);
                return level;
            case 39:
            {
                level = K.NewLevel(n, "ONE BUTTON DROPS ALL CRATES"); r = level.transform;
                DoorHinge[] fronts =
                {
                    K.Crate(r, "Boss_1", -1.95f, 2.8f), K.Crate(r, "Boss_2", -0.65f, 2.8f),
                    K.Crate(r, "Boss_3", 0.65f, 2.8f), K.Crate(r, "Boss_4", 1.95f, 2.8f)
                };
                K.Button(r, "All", new Vector3(0f, 3.5f, 2.1f), fronts);
                K.Pipe(r, "Boss_Pipe_1", -1.3f, 1.6f, 1.0f, 1.0f);
                K.Pipe(r, "Boss_Pipe_2", 1.3f, 1.6f, 0.9f, 1.1f);
                return level;
            }
            case 40:
            {
                level = K.NewLevel(n, "MILESTONE: WALL, JUMPERS, PIPE, SKY"); r = level.transform;
                DoorHinge wall = K.Wall(r, "Left", -2.3f, -0.1f, 1.9f, true);
                K.Button(r, "Left", new Vector3(-2.75f, 1.05f, 1.6f), wall);
                K.Ground(r, "Boss_Behind_1", -1.6f, 2.9f);
                K.Ground(r, "Boss_Behind_2", -0.6f, 2.9f, 2);
                K.Trampoline(r, "Boss_Jump_1", 0.8f, 3.0f, 1.2f, 2.7f);
                K.Trampoline(r, "Boss_Jump_2", 1.9f, 3.0f, 1.2f, 3.0f);
                K.Pipe(r, "Boss_Pipe", 1.35f, 1.8f, 0.9f, 1.0f);
                K.Waves(r, "Parachute", 2, true, 0.6f, V(0.4f, 1.7f), V(-0.4f, 1.7f));
                return level;
            }
            case 41:
                level = K.NewLevel(n, "PIPES BELOW, UFOS ABOVE"); r = level.transform;
                K.Pipe(r, "Boss_1", -1.7f, 1.9f, 0.9f, 1.0f);
                K.Pipe(r, "Boss_2", 0f, 1.9f, 0.8f, 1.1f);
                K.Pipe(r, "Boss_3", 1.7f, 1.9f, 0.9f, 0.9f);
                K.Ufo(r, "Boss_4", -1.0f, 3.2f, 0.6f, 1.2f);
                K.Ufo(r, "Boss_5", 1.0f, 3.2f, 0.6f, 1.0f);
                return level;
            case 42:
                level = K.NewLevel(n, "DOUBLE WAVES: KO ALL NINE"); r = level.transform;
                K.Ground(r, "Boss_1", -1.2f, 2.2f);
                K.Ground(r, "Boss_2", 0f, 2.2f);
                K.Ground(r, "Boss_3", 1.2f, 2.2f);
                K.Waves(r, "Ground", 3, false, 0.4f, V(-1.8f, 3.0f), V(0f, 3.1f), V(1.8f, 3.0f));
                K.Waves(r, "Parachute", 3, true, 0.7f, V(-0.6f, 1.8f), V(0.6f, 1.8f), V(0f, 2.8f));
                return level;
            case 43:
            {
                level = K.NewLevel(n, "POP THE PODS WITH ONE BUTTON"); r = level.transform;
                DoorHinge[] lids =
                {
                    K.Pod(r, "Boss_1", -1.95f, 2.8f), K.Pod(r, "Boss_2", -0.65f, 2.8f, 2),
                    K.Pod(r, "Boss_3", 0.65f, 2.8f, 2), K.Pod(r, "Boss_4", 1.95f, 2.8f)
                };
                K.Button(r, "All", new Vector3(0f, 1.05f, 1.5f), lids);
                return level;
            }
            case 44:
            {
                level = K.NewLevel(n, "WALL BUTTONS: JUMPERS PEEK OVER"); r = level.transform;
                DoorHinge left = K.Wall(r, "Left", -2.3f, -0.1f, 1.9f, true);
                DoorHinge right = K.Wall(r, "Right", 0.1f, 2.3f, 1.9f, false);
                K.Button(r, "Left", new Vector3(-2.75f, 1.05f, 1.6f), left);
                K.Button(r, "Right", new Vector3(2.75f, 1.05f, 1.6f), right);
                K.Trampoline(r, "Boss_1", -1.6f, 2.9f, 0.7f, 2.2f);
                K.Trampoline(r, "Boss_2", -0.6f, 2.9f, 0.7f, 2.6f, 2);
                K.Trampoline(r, "Boss_3", 0.6f, 2.9f, 0.7f, 2.4f, 2);
                K.Trampoline(r, "Boss_4", 1.6f, 2.9f, 0.7f, 2.8f);
                return level;
            }
            case 45:
                level = K.NewLevel(n, "MILESTONE: UFO BOSS AND HIS PLANES"); r = level.transform;
                K.Ufo(r, "Boss_UFO_Armored", 0f, 2.8f, 0.7f, 0.8f, 3, 1.2f);
                K.Plane(r, "Boss_Plane_1", 0.7f, 1.9f, 1.4f, false);
                K.Plane(r, "Boss_Plane_2", 3.4f, 4.2f, 1.1f, true);
                K.Ground(r, "Boss_Guard_1", -2.3f, 2.4f, 2);
                K.Ground(r, "Boss_Guard_2", 2.3f, 2.4f, 2);
                return level;
            case 46:
                level = K.NewLevel(n, "ICE FIELD WITH BACKUP"); r = level.transform;
                K.IcedGround(r, "Boss_1", -1.3f, 1.9f);
                K.IcedGround(r, "Boss_2", 0f, 1.9f, 2);
                K.IcedGround(r, "Boss_3", 1.3f, 1.9f);
                K.IcedGround(r, "Boss_4", -0.65f, 3.1f, 2);
                K.IcedGround(r, "Boss_5", 0.65f, 3.1f);
                K.Waves(r, "Ground", 2, false, 0.5f, V(-1.9f, 2.9f), V(1.9f, 2.9f));
                return level;
            case 47:
                level = K.NewLevel(n, "KARTS AROUND AN ARMORED BOSS"); r = level.transform;
                K.Karts(r, 4, 2.0f, 2.2f, 0.75f, 2.4f, 1);
                K.Ground(r, "Boss_Armored", 0f, 2.4f, 3);
                K.Pipe(r, "Boss_Pipe_1", -3.0f, 2.4f, 0.9f, 1.0f);
                K.Pipe(r, "Boss_Pipe_2", 3.0f, 2.4f, 1.0f, 0.9f);
                return level;
            case 48:
                level = K.NewLevel(n, "ARMORED PAIR + SIX FROM THE SKY"); r = level.transform;
                K.Ground(r, "Boss_Armored_1", -0.9f, 2.8f, 2);
                K.Ground(r, "Boss_Armored_2", 0.9f, 2.8f, 2);
                K.Waves(r, "Parachute", 6, true, 0.4f, V(-1.8f, 2.0f), V(0f, 1.8f), V(1.8f, 2.0f));
                return level;
            case 49:
            {
                level = K.NewLevel(n, "RUNNER: PUNCH THEM ALONG THE TRACK"); r = level.transform;
                K.RunnerTrack(r, 4f, 50f, 5f);
                float[] xs = { -1.2f, 1.2f, 0f, -1.4f, 1.4f, -0.6f, 0.6f, 0f };
                for (int i = 0; i < xs.Length; i++)
                {
                    float z = 9f + i * 5f;
                    if (i == 3 || i == 6) K.Trampoline(r, "Boss_" + (i + 1), xs[i], z, 0.9f, 2.5f);
                    else K.Ground(r, "Boss_" + (i + 1), xs[i], z, i == 7 ? 3 : 1, i == 7 ? 1.3f : 1f);
                }
                return level;
            }
            case 50:
                level = K.NewLevel(n, "FINAL: THE GIANT BOSS TAKES FIVE HITS"); r = level.transform;
                K.Ground(r, "Boss_Giant", 0f, 3.1f, 5, 1.8f);
                K.Pipe(r, "Boss_Pipe_1", -1.8f, 1.9f, 0.9f, 1.0f);
                K.Pipe(r, "Boss_Pipe_2", 1.8f, 1.9f, 1.0f, 0.9f);
                K.Trampoline(r, "Boss_Jump_1", -2.1f, 3.0f, 1.1f, 2.6f, 2);
                K.Trampoline(r, "Boss_Jump_2", 2.1f, 3.0f, 1.1f, 2.9f, 2);
                K.Waves(r, "Parachute", 4, true, 0.5f, V(-0.9f, 1.8f), V(0.9f, 1.8f));
                return level;
            default:
                throw new ArgumentOutOfRangeException(nameof(n), "No recipe for Level " + n);
        }
    }
}
