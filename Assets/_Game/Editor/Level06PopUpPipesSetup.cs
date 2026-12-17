using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Builds Level_06: four pipes on the stage; a boss pops out of each on its own rhythm (PopUpTarget).
// Hidden bosses have colliders off, so the player must time punches. Appends Level_06 to the LevelList.
[InitializeOnLoad]
public static class Level06PopUpPipesSetup
{
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    const string LevelPath = LevelFolder + "/Level_06.prefab";
    const string EnemyPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    const string LevelListPath = "Assets/_Game/Levels/PrototypeLevelList.asset";
    const string PipeMaterialPath = "Assets/_Game/Prefabs/Props/Mat_Pipe.mat";
    const string RequiredUnityVersion = "6000.3.28f1";
    const string SetupRequestFileName = "Level06PopUpPipesSetup.pending";

    // Matches the boss placement used by Level_01 (standing on the stage top).
    const float BossScale = 1.1484771f;
    const float BossLocalY = 0.3868431f;
    const float StageTopY = 0.36f;
    const float PipeHeight = 0.5f;
    const float PipeDiameter = 1.0f;

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static string SetupRequestPath => Path.Combine(ProjectRoot, "ProjectSettings", SetupRequestFileName);
    static bool lastRunSucceeded;

    static Level06PopUpPipesSetup()
    {
        if (!File.Exists(SetupRequestPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (Application.unityVersion != RequiredUnityVersion)
            {
                Debug.LogWarning("Level 6 setup is queued for Unity " + RequiredUnityVersion + "; current editor is " + Application.unityVersion + ". The request was kept.");
                return;
            }
            if (File.Exists(SetupRequestPath)) File.Delete(SetupRequestPath);
            BuildLevelSix();
        };
    }

    // Batch-mode entry: Unity.exe -batchmode -projectPath . -executeMethod Level06PopUpPipesSetup.RunBatch
    public static void RunBatch()
    {
        BuildLevelSix();
        EditorApplication.Exit(lastRunSucceeded ? 0 : 1);
    }

    [MenuItem("Annoying Boss Punch/6. Build Level 6 (Pop-Up Pipes)")]
    static void BuildLevelSix()
    {
        lastRunSucceeded = false;
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        LevelList levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (enemyLayer < 0 || enemyPrefab == null || enemyPrefab.GetComponent<RagdollEnemy>() == null || levelList == null)
        {
            EditorUtility.DisplayDialog("Level 6 setup stopped", "Enemy layer, RagdollEnemy prefab or PrototypeLevelList is missing.", "OK");
            return;
        }

        string backupDir = Path.Combine(ProjectRoot, "ProjectBackups", "Level06_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(backupDir);
        File.Copy(Path.Combine(ProjectRoot, LevelListPath), Path.Combine(backupDir, "PrototypeLevelList.asset"), true);
        string existingLevel = Path.Combine(ProjectRoot, LevelPath);
        if (File.Exists(existingLevel)) File.Copy(existingLevel, Path.Combine(backupDir, "Level_06.prefab"), true);

        GameObject root = null;
        try
        {
            Material pipeMaterial = CreateColorMaterial(PipeMaterialPath, new Color(0.16f, 0.62f, 0.24f));

            root = new GameObject("Level_06");
            // x, z on the stage; shown/hidden seconds give each pipe its own rhythm.
            Vector2[] spots = { new Vector2(-1.6f, 2.0f), new Vector2(-0.55f, 3.0f), new Vector2(0.55f, 3.0f), new Vector2(1.6f, 2.0f) };
            float[] shownTimes = { 1.3f, 1.0f, 1.5f, 1.1f };
            float[] hiddenTimes = { 0.9f, 1.2f, 0.7f, 1.0f };

            for (int i = 0; i < spots.Length; i++)
            {
                GameObject pipeRoot = new GameObject("Pipe_0" + (i + 1));
                pipeRoot.transform.SetParent(root.transform, false);
                pipeRoot.transform.localPosition = new Vector3(spots[i].x, 0f, spots[i].y);

                GameObject pipeVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pipeVisual.name = "PipeVisual";
                pipeVisual.transform.SetParent(pipeRoot.transform, false);
                pipeVisual.transform.localPosition = new Vector3(0f, StageTopY + PipeHeight * 0.5f, 0f);
                pipeVisual.transform.localScale = new Vector3(PipeDiameter, PipeHeight * 0.5f, PipeDiameter);
                pipeVisual.GetComponent<Renderer>().sharedMaterial = pipeMaterial;
                // No collider: a knocked-out ragdoll inside the pipe would otherwise be shoved out violently.
                UnityEngine.Object.DestroyImmediate(pipeVisual.GetComponent<Collider>());

                GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, pipeRoot.transform);
                boss.name = "Boss_" + (i + 1);
                boss.transform.localPosition = new Vector3(0f, BossLocalY, 0f);
                boss.transform.localRotation = Quaternion.identity;
                boss.transform.localScale = Vector3.one * BossScale;

                PopUpTarget popUp = pipeRoot.AddComponent<PopUpTarget>();
                popUp.enemy = boss.GetComponent<RagdollEnemy>();
                // Deep enough that the whole body sits under the stage top while hidden.
                popUp.hiddenOffset = new Vector3(0f, -2.4f, 0f);
                popUp.shownTime = shownTimes[i];
                popUp.hiddenTime = hiddenTimes[i];
                popUp.moveTime = 0.2f;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, LevelPath);
            if (saved == null) throw new InvalidOperationException("Could not save " + LevelPath);
            AddToLevelList(levelList, saved, 5);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            lastRunSucceeded = true;
            Debug.Log("Level 6 configured: four pop-up pipes, Level_06 is entry 6 of PrototypeLevelList. Backups: " + backupDir);
            EditorUtility.DisplayDialog("Level 6 ready", "Level 6 has four pipes; each boss pops up on its own rhythm. Level_06 was added to PrototypeLevelList.", "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Level 6 setup failed", exception.Message + "\nBackups are in " + backupDir, "OK");
        }
        finally
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
        }
    }

    static void AddToLevelList(LevelList list, GameObject levelPrefab, int index)
    {
        GameObject[] current = list.levels ?? new GameObject[0];
        if (current.Length < index)
            throw new InvalidOperationException("PrototypeLevelList needs Levels 1-" + index + " before Level " + (index + 1) + " can be added.");
        GameObject[] updated = new GameObject[Math.Max(current.Length, index + 1)];
        Array.Copy(current, updated, current.Length);
        updated[index] = levelPrefab;
        list.levels = updated;
        EditorUtility.SetDirty(list);
    }

    static Material CreateColorMaterial(string path, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("Could not find a supported shader for " + path);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }
}
