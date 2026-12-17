using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

[InitializeOnLoad]
public static class FirstSliceMechanicsSetup
{
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    const string EnemyPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    const string PropsFolder = "Assets/_Game/Prefabs/Props";
    const string ShardsPath = PropsFolder + "/BreakableShellShards.prefab";
    const string RequiredUnityVersion = "6000.3.28f1";
    const string ShellMaterialPath = PropsFolder + "/Mat_InteractiveShell.mat";
    const string ShardMaterialPath = PropsFolder + "/Mat_ShellShards.mat";
    const string ButtonMaterialPath = PropsFolder + "/Mat_DoorButton.mat";
    const string DoorMaterialPath = PropsFolder + "/Mat_DoorPanel.mat";
    const string SetupRequestFileName = "FirstSliceMechanicsSetup.pending";
    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static string SetupRequestPath => Path.Combine(ProjectRoot, "ProjectSettings", SetupRequestFileName);

    static FirstSliceMechanicsSetup()
    {
        if (!File.Exists(SetupRequestPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (Application.unityVersion != RequiredUnityVersion)
            {
                Debug.LogWarning("First-slice setup is queued for Unity " + RequiredUnityVersion + "; current editor is " + Application.unityVersion + ". The request was kept for the matching editor.");
                return;
            }
            if (File.Exists(SetupRequestPath)) File.Delete(SetupRequestPath);
            BuildMechanicSlice();
        };
    }

    static bool lastRunSucceeded;

    // Batch-mode entry: Unity.exe -batchmode -projectPath . -executeMethod FirstSliceMechanicsSetup.RunBatch
    public static void RunBatch()
    {
        BuildMechanicSlice();
        EditorApplication.Exit(lastRunSucceeded ? 0 : 1);
    }

    [MenuItem("Annoying Boss Punch/5. Build First Slice Mechanics (Levels 2-5)")]
    static void BuildMechanicSlice()
    {
        lastRunSucceeded = false;
        if (Application.unityVersion != RequiredUnityVersion)
        {
            EditorUtility.DisplayDialog("Wrong Unity editor version", "This setup targets Unity " + RequiredUnityVersion + ". Current editor: " + Application.unityVersion + ".", "OK");
            return;
        }

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        if (enemyLayer < 0 || enemyPrefab == null || enemyPrefab.GetComponent<RagdollEnemy>() == null)
        {
            EditorUtility.DisplayDialog("Content setup stopped", "Enemy layer or RagdollEnemy prefab is missing.", "OK");
            return;
        }

        EnsureFolder("Assets/_Game/Prefabs");
        EnsureFolder(PropsFolder);
        string backupDir = Path.Combine(ProjectRoot, "ProjectBackups", "FirstSlice_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(backupDir);
        BackupPrefab("Level_02", backupDir);
        BackupPrefab("Level_03", backupDir);
        BackupPrefab("Level_04", backupDir);
        BackupPrefab("Level_05", backupDir);

        try
        {
            Material shellMaterial = CreateColorMaterial(ShellMaterialPath, new Color(0.92f, 0.22f, 0.08f));
            Material shardMaterial = CreateColorMaterial(ShardMaterialPath, new Color(1f, 0.48f, 0.16f));
            Material buttonMaterial = CreateColorMaterial(ButtonMaterialPath, new Color(1f, 0.72f, 0.08f));
            Material doorMaterial = CreateColorMaterial(DoorMaterialPath, new Color(0.18f, 0.34f, 0.48f));
            GameObject shardsPrefab = CreateShardsPrefab(shardMaterial);
            BuildLevelTwo(enemyPrefab, shardsPrefab, enemyLayer, shellMaterial);
            BuildLevelThree(enemyLayer, buttonMaterial, doorMaterial);
            BuildLevelFour();
            BuildLevelFive();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            lastRunSucceeded = true;
            Debug.Log("First slice configured: L2 shells/reinforcements; L3 button/door; L4 moving targets; L5 armored final boss. Backups: " + backupDir);
            EditorUtility.DisplayDialog("First slice mechanics ready", "Level 2 has breakable shells and reinforcements. Level 3 has a punchable door button. Level 4 has moving targets. Level 5 has an armored final boss. Prefab backups were saved under ProjectBackups.", "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Content setup failed", exception.Message + "\nOriginal prefab backups are in " + backupDir, "OK");
        }
    }

    static void BuildLevelTwo(GameObject enemyPrefab, GameObject shardsPrefab, int enemyLayer, Material shellMaterial)
    {
        string path = LevelFolder + "/Level_02.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform props = FindOrCreate(root.transform, "Props");
            RemoveChild(props, "BreakableShells");
            GameObject shells = new GameObject("BreakableShells");
            shells.transform.SetParent(props, false);

            for (int i = 0; i < 2; i++)
            {
                GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shell.name = "BreakableShell_0" + (i + 1);
                shell.layer = enemyLayer;
                shell.transform.SetParent(shells.transform, false);
                shell.transform.localPosition = new Vector3(i == 0 ? -0.8f : 0.8f, 0.55f, 1.75f);
                shell.transform.localScale = new Vector3(0.62f, 1.1f, 0.58f);
                shell.GetComponent<Renderer>().sharedMaterial = shellMaterial;
                BreakableShell breakable = shell.AddComponent<BreakableShell>();
                breakable.shardsPrefab = shardsPrefab;
                breakable.explosionForce = 3f;
            }

            RemoveChild(root.transform, "WaveSpawner");
            RemoveChild(root.transform, "WaveSpawner_Reinforcements");
            GameObject spawnerObject = new GameObject("WaveSpawner_Reinforcements");
            spawnerObject.transform.SetParent(root.transform, false);
            Transform pointA = NewChild(spawnerObject.transform, "SpawnPoint_01", new Vector3(-0.75f, 0.4f, 4.5f));
            Transform pointB = NewChild(spawnerObject.transform, "SpawnPoint_02", new Vector3(0.75f, 0.4f, 4.5f));
            WaveSpawner spawner = spawnerObject.AddComponent<WaveSpawner>();
            spawner.waves = new[] { enemyPrefab.GetComponent<RagdollEnemy>(), enemyPrefab.GetComponent<RagdollEnemy>() };
            spawner.spawnPoints = new[] { pointA, pointB };
            spawner.delay = 1.0f;

            Transform extra = root.transform.Find("Boss_4");
            if (extra != null) UnityEngine.Object.DestroyImmediate(extra.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void BuildLevelThree(int enemyLayer, Material buttonMaterial, Material doorMaterial)
    {
        string path = LevelFolder + "/Level_03.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform[] enemies = new Transform[5];
            for (int i = 0; i < enemies.Length; i++)
                enemies[i] = root.transform.Find("Boss_" + (i + 1));
            if (Array.Exists(enemies, item => item == null))
                throw new InvalidOperationException("Level_03 must have Boss_1 through Boss_5 before arranging the button-door puzzle.");

            Vector3[] positions =
            {
                new Vector3(-0.65f, 0.3868431f, 2.4f),
                new Vector3(0.65f, 0.3868431f, 2.4f),
                new Vector3(-1.1f, 0.3868431f, 4.2f),
                new Vector3(0f, 0.3868431f, 4.2f),
                new Vector3(1.1f, 0.3868431f, 4.2f)
            };
            for (int i = 0; i < enemies.Length; i++) enemies[i].localPosition = positions[i];

            Transform props = FindOrCreate(root.transform, "Props");
            RemoveChild(props, "DoorPuzzle");
            GameObject puzzle = new GameObject("DoorPuzzle");
            puzzle.transform.SetParent(props, false);

            GameObject pivot = new GameObject("DoorHinge_Pivot");
            pivot.layer = enemyLayer;
            pivot.transform.SetParent(puzzle.transform, false);
            pivot.transform.localPosition = new Vector3(-1.15f, 0f, 3.15f);
            DoorHinge hinge = pivot.AddComponent<DoorHinge>();
            hinge.axis = Vector3.up;
            hinge.angle = -90f;
            hinge.time = 0.4f;

            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "DoorPanel";
            door.layer = enemyLayer;
            door.transform.SetParent(pivot.transform, false);
            door.transform.localPosition = new Vector3(1.15f, 1.0f, 0f);
            door.transform.localScale = new Vector3(2.3f, 2.0f, 0.28f);
            door.GetComponent<Renderer>().sharedMaterial = doorMaterial;

            GameObject buttonObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            buttonObject.name = "ButtonTrigger";
            buttonObject.layer = enemyLayer;
            buttonObject.transform.SetParent(puzzle.transform, false);
            buttonObject.transform.localPosition = new Vector3(-1.85f, 1.05f, 2.25f);
            buttonObject.transform.localScale = new Vector3(0.38f, 0.38f, 0.22f);
            buttonObject.GetComponent<Renderer>().sharedMaterial = buttonMaterial;
            ButtonTrigger button = buttonObject.AddComponent<ButtonTrigger>();
            button.buttonRenderer = buttonObject.GetComponent<Renderer>();
            if (button.onPressed == null) button.onPressed = new UnityEngine.Events.UnityEvent();
            UnityEventTools.AddPersistentListener(button.onPressed, hinge.Open);

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void BuildLevelFour()
    {
        string path = LevelFolder + "/Level_04.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int count = 0;
            foreach (RagdollEnemy enemy in root.GetComponentsInChildren<RagdollEnemy>(true))
            {
                SimpleMotion motion = enemy.GetComponent<SimpleMotion>();
                if (motion == null) motion = enemy.gameObject.AddComponent<SimpleMotion>();
                motion.moveAxis = Vector3.up;
                motion.amount = 0.14f;
                motion.speed = 1.8f + (count % 3) * 0.55f;
                motion.bounce = true;
                motion.stopWhenKO = enemy;
                count++;
            }
            if (count == 0) throw new InvalidOperationException("Level_04 needs at least one RagdollEnemy.");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void BuildLevelFive()
    {
        string path = LevelFolder + "/Level_05.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform finalBoss = root.transform.Find("Boss_5");
            if (finalBoss == null) throw new InvalidOperationException("Level_05 needs Boss_5 to serve as the armored final boss.");
            RagdollEnemy enemy = finalBoss.GetComponent<RagdollEnemy>();
            if (enemy == null) throw new InvalidOperationException("Level_05 Boss_5 is missing RagdollEnemy.");
            enemy.hitsToKO = 2;

            Transform[] otherBosses = new Transform[4];
            for (int i = 0; i < otherBosses.Length; i++)
                otherBosses[i] = root.transform.Find("Boss_" + (i + 1));
            if (Array.Exists(otherBosses, item => item == null))
                throw new InvalidOperationException("Level_05 must have Boss_1 through Boss_4 alongside Boss_5.");

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static GameObject CreateShardsPrefab(Material shardMaterial)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ShardsPath);
        if (existing != null)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(ShardsPath);
            try
            {
                foreach (Renderer renderer in contents.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterial = shardMaterial;
                PrefabUtility.SaveAsPrefabAsset(contents, ShardsPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            return AssetDatabase.LoadAssetAtPath<GameObject>(ShardsPath);
        }

        GameObject root = new GameObject("BreakableShellShards");
        Vector3[] offsets =
        {
            new Vector3(-0.2f, -0.2f, -0.15f), new Vector3(0.2f, -0.15f, 0.12f),
            new Vector3(-0.15f, 0.2f, 0.1f), new Vector3(0.18f, 0.18f, -0.12f)
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Shard_0" + (i + 1);
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = offsets[i];
            piece.transform.localScale = Vector3.one * 0.28f;
            piece.GetComponent<Renderer>().sharedMaterial = shardMaterial;
            piece.AddComponent<Rigidbody>().mass = 0.35f;
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ShardsPath);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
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

    static Transform FindOrCreate(Transform parent, string name)
    {
        Transform found = parent.Find(name);
        if (found != null) return found;
        GameObject created = new GameObject(name);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    static Transform NewChild(Transform parent, string name, Vector3 position)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = position;
        return child.transform;
    }

    static void RemoveChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
    }

    static void BackupPrefab(string name, string backupDirectory)
    {
        string path = LevelFolder + "/" + name + ".prefab";
        string fullPath = Path.Combine(ProjectRoot, path.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) throw new FileNotFoundException("Missing prefab " + fullPath);
        File.Copy(fullPath, Path.Combine(backupDirectory, name + ".prefab"), true);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folder = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
