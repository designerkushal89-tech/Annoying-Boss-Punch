using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Builds Levels 7-10 and appends them to PrototypeLevelList (entries 7-10):
//  7  Trampolines   - bosses bounce on pads (SimpleMotion bounce).
//  8  Karts         - drivers loop the stage on a track (PathMover); the kart keeps driving after a KO.
//  9  Ice blocks    - every boss is frozen in ice; the first hit shatters the ice (BreakableShell).
//  10 Finale        - three-hit armored boss, two bouncing guards, two parachute reinforcements (WaveSpawner).
[InitializeOnLoad]
public static class Levels07To10Setup
{
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    const string PropsFolder = "Assets/_Game/Prefabs/Props";
    const string EnemyPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    const string LevelListPath = "Assets/_Game/Levels/PrototypeLevelList.asset";
    const string IceShardsPath = PropsFolder + "/IceShards.prefab";
    const string RequiredUnityVersion = "6000.3.28f1";
    const string SetupRequestFileName = "Levels07To10Setup.pending";

    // Matches the boss placement used by Level_01 (standing on the stage top).
    const float BossScale = 1.1484771f;
    const float BossLocalY = 0.3868431f;
    const float StageTopY = 0.36f;

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static string SetupRequestPath => Path.Combine(ProjectRoot, "ProjectSettings", SetupRequestFileName);
    static bool lastRunSucceeded;

    static Levels07To10Setup()
    {
        if (!File.Exists(SetupRequestPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (Application.unityVersion != RequiredUnityVersion)
            {
                Debug.LogWarning("Levels 7-10 setup is queued for Unity " + RequiredUnityVersion + "; current editor is " + Application.unityVersion + ". The request was kept.");
                return;
            }
            if (File.Exists(SetupRequestPath)) File.Delete(SetupRequestPath);
            BuildLevels();
        };
    }

    // Batch-mode entry: Unity.exe -batchmode -projectPath . -executeMethod Levels07To10Setup.RunBatch
    public static void RunBatch()
    {
        BuildLevels();
        EditorApplication.Exit(lastRunSucceeded ? 0 : 1);
    }

    [MenuItem("Annoying Boss Punch/7. Build Levels 7-10")]
    static void BuildLevels()
    {
        lastRunSucceeded = false;
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        LevelList levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (enemyLayer < 0 || enemyPrefab == null || enemyPrefab.GetComponent<RagdollEnemy>() == null || levelList == null)
        {
            EditorUtility.DisplayDialog("Levels 7-10 setup stopped", "Enemy layer, RagdollEnemy prefab or PrototypeLevelList is missing.", "OK");
            return;
        }
        if (levelList.Count < 6)
        {
            EditorUtility.DisplayDialog("Levels 7-10 setup stopped", "PrototypeLevelList needs Levels 1-6 first (run menu item 6).", "OK");
            return;
        }

        string backupDir = Path.Combine(ProjectRoot, "ProjectBackups", "Levels07To10_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(backupDir);
        File.Copy(Path.Combine(ProjectRoot, LevelListPath), Path.Combine(backupDir, "PrototypeLevelList.asset"), true);
        for (int n = 7; n <= 10; n++)
        {
            string existing = Path.Combine(ProjectRoot, LevelPath(n));
            if (File.Exists(existing)) File.Copy(existing, Path.Combine(backupDir, LevelName(n) + ".prefab"), true);
        }

        try
        {
            Material padMaterial = CreateColorMaterial(PropsFolder + "/Mat_Trampoline.mat", new Color(0.15f, 0.45f, 0.95f), false);
            Material kartMaterial = CreateColorMaterial(PropsFolder + "/Mat_Kart.mat", new Color(0.9f, 0.12f, 0.12f), false);
            Material iceMaterial = CreateColorMaterial(PropsFolder + "/Mat_Ice.mat", new Color(0.62f, 0.88f, 1f, 0.45f), true);
            Material iceShardMaterial = CreateColorMaterial(PropsFolder + "/Mat_IceShards.mat", new Color(0.78f, 0.94f, 1f), false);
            Material armorMaterial = CreateColorMaterial(PropsFolder + "/Mat_FinalePlatform.mat", new Color(0.55f, 0.55f, 0.6f), false);
            GameObject iceShards = CreateShardsPrefab(IceShardsPath, "IceShards", iceShardMaterial);

            GameObject[] built =
            {
                Save(BuildTrampolines(enemyPrefab, padMaterial), 7),
                Save(BuildKarts(enemyPrefab, kartMaterial), 8),
                Save(BuildIceBlocks(enemyPrefab, enemyLayer, iceMaterial, iceShards), 9),
                Save(BuildFinale(enemyPrefab, padMaterial, armorMaterial), 10),
            };

            GameObject[] current = levelList.levels;
            GameObject[] updated = new GameObject[Math.Max(current.Length, 10)];
            Array.Copy(current, updated, current.Length);
            for (int i = 0; i < built.Length; i++) updated[6 + i] = built[i];
            levelList.levels = updated;
            EditorUtility.SetDirty(levelList);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            lastRunSucceeded = true;
            Debug.Log("Levels 7-10 configured: trampolines, karts, ice blocks, finale; PrototypeLevelList now has " + levelList.Count + " levels. Backups: " + backupDir);
            EditorUtility.DisplayDialog("Levels 7-10 ready", "Level 7 trampolines, Level 8 karts, Level 9 ice blocks, Level 10 finale. They were added to PrototypeLevelList.", "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Levels 7-10 setup failed", exception.Message + "\nBackups are in " + backupDir, "OK");
        }
    }

    // ---------- Level 7: trampolines ----------
    static GameObject BuildTrampolines(GameObject enemyPrefab, Material padMaterial)
    {
        GameObject root = new GameObject(LevelName(7));
        Vector3[] spots = { new Vector3(-1.65f, 0f, 2.1f), new Vector3(-0.55f, 0f, 2.9f), new Vector3(0.55f, 0f, 2.1f), new Vector3(1.65f, 0f, 2.9f) };
        float[] speeds = { 2.4f, 2.9f, 2.2f, 3.1f };
        for (int i = 0; i < spots.Length; i++)
        {
            Transform spot = NewChild(root.transform, "Trampoline_0" + (i + 1), spots[i]);
            AddPad(spot, padMaterial, 0.95f);
            RagdollEnemy boss = AddBoss(enemyPrefab, spot, "Boss_" + (i + 1), new Vector3(0f, BossLocalY, 0f));
            AddBounce(boss, 1.3f, speeds[i]);
        }
        return root;
    }

    // ---------- Level 8: karts ----------
    static GameObject BuildKarts(GameObject enemyPrefab, Material kartMaterial)
    {
        GameObject root = new GameObject(LevelName(8));
        Transform track = NewChild(root.transform, "KartTrack", Vector3.zero);
        const int pointCount = 8;
        Transform[] points = new Transform[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            float angle = i * Mathf.PI * 2f / pointCount;
            // An oval that stays inside the stage ellipse (radius 3.5 x 1.2 around z 2.4).
            points[i] = NewChild(track, "Point_0" + (i + 1), new Vector3(Mathf.Cos(angle) * 2.2f, 0f, 2.4f + Mathf.Sin(angle) * 0.75f));
        }

        int[] starts = { 0, 3, 5 };
        float[] speeds = { 1.4f, 1.6f, 1.5f };
        for (int i = 0; i < starts.Length; i++)
        {
            Transform kart = NewChild(root.transform, "Kart_0" + (i + 1), points[starts[i]].localPosition);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "KartBody";
            body.transform.SetParent(kart, false);
            body.transform.localPosition = new Vector3(0f, StageTopY + 0.2f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.35f, 1.2f);
            body.GetComponent<Renderer>().sharedMaterial = kartMaterial;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            AddBoss(enemyPrefab, kart, "Boss_" + (i + 1), new Vector3(0f, BossLocalY, 0f));
            PathMover mover = kart.gameObject.AddComponent<PathMover>();
            mover.points = points;
            mover.speed = speeds[i];
            mover.startPoint = starts[i];
        }
        return root;
    }

    // ---------- Level 9: ice blocks ----------
    static GameObject BuildIceBlocks(GameObject enemyPrefab, int enemyLayer, Material iceMaterial, GameObject iceShards)
    {
        GameObject root = new GameObject(LevelName(9));
        Vector3[] spots =
        {
            new Vector3(-1.3f, BossLocalY, 2.1f), new Vector3(0f, BossLocalY, 2.1f), new Vector3(1.3f, BossLocalY, 2.1f),
            new Vector3(-0.65f, BossLocalY, 3.2f), new Vector3(0.65f, BossLocalY, 3.2f)
        };
        Transform iceParent = NewChild(root.transform, "IceBlocks", Vector3.zero);
        for (int i = 0; i < spots.Length; i++)
        {
            RagdollEnemy boss = AddBoss(enemyPrefab, root.transform, "Boss_" + (i + 1), spots[i]);
            Bounds bounds = RendererBounds(boss.gameObject);

            GameObject ice = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ice.name = "IceBlock_0" + (i + 1);
            ice.layer = enemyLayer;
            ice.transform.SetParent(iceParent, false);
            Vector3 size = bounds.size + new Vector3(0.15f, 0.1f, 0.15f);
            size.x = Mathf.Min(size.x, 1.15f);
            size.z = Mathf.Min(size.z, 0.9f);
            ice.transform.localPosition = root.transform.InverseTransformPoint(bounds.center);
            ice.transform.localScale = size;
            ice.GetComponent<Renderer>().sharedMaterial = iceMaterial;
            BreakableShell shell = ice.AddComponent<BreakableShell>();
            shell.shardsPrefab = iceShards;
            shell.explosionForce = 3f;
        }
        return root;
    }

    // ---------- Level 10: finale ----------
    static GameObject BuildFinale(GameObject enemyPrefab, Material padMaterial, Material platformMaterial)
    {
        GameObject root = new GameObject(LevelName(10));

        Transform platform = NewChild(root.transform, "ArmoredBossPlatform", new Vector3(0f, 0f, 3.1f));
        GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plinth.name = "Plinth";
        plinth.transform.SetParent(platform, false);
        plinth.transform.localPosition = new Vector3(0f, StageTopY + 0.05f, 0f);
        plinth.transform.localScale = new Vector3(1.2f, 0.05f, 1.2f);
        plinth.GetComponent<Renderer>().sharedMaterial = platformMaterial;
        RagdollEnemy armored = AddBoss(enemyPrefab, platform, "Boss_Armored", new Vector3(0f, BossLocalY + 0.1f, 0f));
        armored.hitsToKO = 3;
        armored.transform.localScale = Vector3.one * BossScale * 1.2f;

        Vector3[] guardSpots = { new Vector3(-1.5f, 0f, 2.1f), new Vector3(1.5f, 0f, 2.1f) };
        float[] speeds = { 2.6f, 3.0f };
        for (int i = 0; i < guardSpots.Length; i++)
        {
            Transform spot = NewChild(root.transform, "Trampoline_0" + (i + 1), guardSpots[i]);
            AddPad(spot, padMaterial, 0.95f);
            RagdollEnemy guard = AddBoss(enemyPrefab, spot, "Boss_Guard_0" + (i + 1), new Vector3(0f, BossLocalY, 0f));
            AddBounce(guard, 1.1f, speeds[i]);
        }

        Transform spawnerRoot = NewChild(root.transform, "WaveSpawner_Parachute", Vector3.zero);
        Transform pointA = NewChild(spawnerRoot, "DropPoint_01", new Vector3(-0.8f, BossLocalY, 2.0f));
        Transform pointB = NewChild(spawnerRoot, "DropPoint_02", new Vector3(0.8f, BossLocalY, 2.0f));
        WaveSpawner spawner = spawnerRoot.gameObject.AddComponent<WaveSpawner>();
        RagdollEnemy enemyComponent = enemyPrefab.GetComponent<RagdollEnemy>();
        spawner.waves = new[] { enemyComponent, enemyComponent };
        spawner.spawnPoints = new[] { pointA, pointB };
        spawner.delay = 0.6f;
        spawner.parachute = true;
        spawner.dropHeight = 5f;
        spawner.dropTime = 1.8f;
        return root;
    }

    // ---------- helpers ----------
    static string LevelName(int number) => "Level_" + number.ToString("00");
    static string LevelPath(int number) => LevelFolder + "/" + LevelName(number) + ".prefab";

    static GameObject Save(GameObject root, int number)
    {
        try
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, LevelPath(number));
            if (saved == null) throw new InvalidOperationException("Could not save " + LevelPath(number));
            return saved;
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static RagdollEnemy AddBoss(GameObject enemyPrefab, Transform parent, string name, Vector3 localPosition)
    {
        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, parent);
        boss.name = name;
        boss.transform.localPosition = localPosition;
        boss.transform.localRotation = Quaternion.identity;
        boss.transform.localScale = Vector3.one * BossScale;
        return boss.GetComponent<RagdollEnemy>();
    }

    static void AddBounce(RagdollEnemy boss, float height, float speed)
    {
        SimpleMotion motion = boss.gameObject.AddComponent<SimpleMotion>();
        motion.moveAxis = Vector3.up;
        motion.amount = height;
        motion.speed = speed;
        motion.bounce = true;
        motion.stopWhenKO = boss;
    }

    static void AddPad(Transform parent, Material material, float diameter)
    {
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "Pad";
        pad.transform.SetParent(parent, false);
        pad.transform.localPosition = new Vector3(0f, StageTopY + 0.03f, 0f);
        pad.transform.localScale = new Vector3(diameter, 0.03f, diameter);
        pad.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
    }

    static Transform NewChild(Transform parent, string name, Vector3 localPosition)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        return child.transform;
    }

    static Bounds RendererBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new InvalidOperationException(target.name + " has no renderers to size the ice block.");
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static GameObject CreateShardsPrefab(string path, string name, Material material)
    {
        GameObject root = new GameObject(name);
        Vector3[] offsets =
        {
            new Vector3(-0.2f, -0.2f, -0.15f), new Vector3(0.2f, -0.15f, 0.12f),
            new Vector3(-0.15f, 0.2f, 0.1f), new Vector3(0.18f, 0.18f, -0.12f),
            new Vector3(0f, 0.45f, 0f), new Vector3(0f, -0.45f, 0.05f)
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Shard_0" + (i + 1);
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = offsets[i];
            piece.transform.localScale = Vector3.one * 0.26f;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            piece.AddComponent<Rigidbody>().mass = 0.3f;
        }
        try { return PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Material CreateColorMaterial(string path, Color color, bool transparent)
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
        if (transparent)
        {
            // URP Lit transparent surface.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(material);
        return material;
    }
}
