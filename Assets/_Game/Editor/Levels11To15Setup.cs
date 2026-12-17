using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

// Builds Levels 11-15 and puts them in PrototypeLevelList entries 11-15:
//  11 Door gauntlet - two doors, each with its own button, hide two bosses each (ButtonTrigger + DoorHinge).
//  12 Wave rush     - two bosses, then a reinforcement after every KO until six are down (WaveSpawner).
//  13 Planes        - bosses ride three planes crossing the sky at different heights (SimpleMotion).
//  14 Held items    - bosses hold a cup or phone; the first hit knocks it away, the second KOs (heldItem, hitsToKO 2).
//  15 UFOs          - bosses float in UFO tractor beams that drift across the stage (SimpleMotion).
[InitializeOnLoad]
public static class Levels11To15Setup
{
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    const string PropsFolder = "Assets/_Game/Prefabs/Props";
    const string EnemyPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    const string LevelListPath = "Assets/_Game/Levels/PrototypeLevelList.asset";
    const string RequiredUnityVersion = "6000.3.28f1";
    const string SetupRequestFileName = "Levels11To15Setup.pending";
    const int FirstLevel = 11;
    const int LastLevel = 15;

    // Matches the boss placement used by Level_01 (standing on the stage top).
    const float BossScale = 1.1484771f;
    const float BossLocalY = 0.3868431f;
    const float StageTopY = 0.36f;

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static string SetupRequestPath => Path.Combine(ProjectRoot, "ProjectSettings", SetupRequestFileName);
    static bool lastRunSucceeded;

    static Levels11To15Setup()
    {
        if (!File.Exists(SetupRequestPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (Application.unityVersion != RequiredUnityVersion)
            {
                Debug.LogWarning("Levels 11-15 setup is queued for Unity " + RequiredUnityVersion + "; current editor is " + Application.unityVersion + ". The request was kept.");
                return;
            }
            if (File.Exists(SetupRequestPath)) File.Delete(SetupRequestPath);
            BuildLevels();
        };
    }

    // Batch-mode entry: Unity.exe -batchmode -projectPath . -executeMethod Levels11To15Setup.RunBatch
    public static void RunBatch()
    {
        BuildLevels();
        EditorApplication.Exit(lastRunSucceeded ? 0 : 1);
    }

    [MenuItem("Annoying Boss Punch/8. Build Levels 11-15")]
    static void BuildLevels()
    {
        lastRunSucceeded = false;
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        LevelList levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (enemyLayer < 0 || enemyPrefab == null || enemyPrefab.GetComponent<RagdollEnemy>() == null || levelList == null)
        {
            EditorUtility.DisplayDialog("Levels 11-15 setup stopped", "Enemy layer, RagdollEnemy prefab or PrototypeLevelList is missing.", "OK");
            return;
        }
        if (levelList.Count < FirstLevel - 1)
        {
            EditorUtility.DisplayDialog("Levels 11-15 setup stopped", "PrototypeLevelList needs Levels 1-10 first (run menu items 6 and 7).", "OK");
            return;
        }

        string backupDir = Path.Combine(ProjectRoot, "ProjectBackups", "Levels11To15_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(backupDir);
        File.Copy(Path.Combine(ProjectRoot, LevelListPath), Path.Combine(backupDir, "PrototypeLevelList.asset"), true);
        for (int n = FirstLevel; n <= LastLevel; n++)
        {
            string existing = Path.Combine(ProjectRoot, LevelPath(n));
            if (File.Exists(existing)) File.Copy(existing, Path.Combine(backupDir, LevelName(n) + ".prefab"), true);
        }

        try
        {
            Material buttonMaterial = CreateColorMaterial(PropsFolder + "/Mat_DoorButton.mat", new Color(1f, 0.72f, 0.08f), false);
            Material doorMaterial = CreateColorMaterial(PropsFolder + "/Mat_DoorPanel.mat", new Color(0.18f, 0.34f, 0.48f), false);
            Material planeMaterial = CreateColorMaterial(PropsFolder + "/Mat_Plane.mat", new Color(0.95f, 0.95f, 0.95f), false);
            Material propellerMaterial = CreateColorMaterial(PropsFolder + "/Mat_Propeller.mat", new Color(0.15f, 0.15f, 0.15f), false);
            Material cupMaterial = CreateColorMaterial(PropsFolder + "/Mat_Cup.mat", new Color(0.95f, 0.9f, 0.8f), false);
            Material phoneMaterial = CreateColorMaterial(PropsFolder + "/Mat_Phone.mat", new Color(0.08f, 0.08f, 0.1f), false);
            Material ufoMaterial = CreateColorMaterial(PropsFolder + "/Mat_UFO.mat", new Color(0.55f, 0.6f, 0.68f), false);
            Material beamMaterial = CreateColorMaterial(PropsFolder + "/Mat_UFOBeam.mat", new Color(0.55f, 1f, 0.45f, 0.3f), true);

            GameObject[] built =
            {
                Save(BuildDoorGauntlet(enemyPrefab, enemyLayer, buttonMaterial, doorMaterial), 11),
                Save(BuildWaveRush(enemyPrefab), 12),
                Save(BuildPlanes(enemyPrefab, planeMaterial, propellerMaterial), 13),
                Save(BuildHeldItems(enemyPrefab, cupMaterial, phoneMaterial), 14),
                Save(BuildUfos(enemyPrefab, ufoMaterial, beamMaterial), 15),
            };

            GameObject[] current = levelList.levels;
            GameObject[] updated = new GameObject[Math.Max(current.Length, LastLevel)];
            Array.Copy(current, updated, current.Length);
            for (int i = 0; i < built.Length; i++) updated[FirstLevel - 1 + i] = built[i];
            levelList.levels = updated;
            EditorUtility.SetDirty(levelList);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            lastRunSucceeded = true;
            Debug.Log("Levels 11-15 configured: door gauntlet, wave rush, planes, held items, UFOs; PrototypeLevelList now has " + levelList.Count + " levels. Backups: " + backupDir);
            EditorUtility.DisplayDialog("Levels 11-15 ready", "Level 11 doors, Level 12 wave rush, Level 13 planes, Level 14 held items, Level 15 UFOs. They were added to PrototypeLevelList.", "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Levels 11-15 setup failed", exception.Message + "\nBackups are in " + backupDir, "OK");
        }
    }

    // ---------- Level 11: door gauntlet ----------
    static GameObject BuildDoorGauntlet(GameObject enemyPrefab, int enemyLayer, Material buttonMaterial, Material doorMaterial)
    {
        GameObject root = new GameObject(LevelName(11));
        // side = -1 builds the left door, +1 the right one. Each door swings back from its outer hinge.
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1f : 1f;
            string label = s == 0 ? "Left" : "Right";
            Transform puzzle = NewChild(root.transform, "DoorPuzzle_" + label, Vector3.zero);

            Transform hingeTransform = NewChild(puzzle, "DoorHinge_Pivot", new Vector3(side * 2.3f, 0f, 2.0f));
            hingeTransform.gameObject.layer = enemyLayer;
            DoorHinge hinge = hingeTransform.gameObject.AddComponent<DoorHinge>();
            hinge.axis = Vector3.up;
            hinge.angle = side < 0f ? -90f : 90f;
            hinge.time = 0.4f;

            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "DoorPanel";
            door.layer = enemyLayer;
            door.transform.SetParent(hingeTransform, false);
            door.transform.localPosition = new Vector3(-side * 1.1f, StageTopY + 1.3f, 0f);
            door.transform.localScale = new Vector3(2.2f, 2.6f, 0.22f);
            door.GetComponent<Renderer>().sharedMaterial = doorMaterial;

            GameObject buttonObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            buttonObject.name = "ButtonTrigger";
            buttonObject.layer = enemyLayer;
            buttonObject.transform.SetParent(puzzle, false);
            buttonObject.transform.localPosition = new Vector3(side * 2.75f, 1.05f, 1.7f);
            buttonObject.transform.localScale = new Vector3(0.38f, 0.38f, 0.22f);
            buttonObject.GetComponent<Renderer>().sharedMaterial = buttonMaterial;
            ButtonTrigger button = buttonObject.AddComponent<ButtonTrigger>();
            button.buttonRenderer = buttonObject.GetComponent<Renderer>();
            if (button.onPressed == null) button.onPressed = new UnityEvent();
            UnityEventTools.AddPersistentListener(button.onPressed, hinge.Open);

            AddBoss(enemyPrefab, root.transform, "Boss_" + label + "_1", new Vector3(side * 0.6f, BossLocalY, 2.9f));
            AddBoss(enemyPrefab, root.transform, "Boss_" + label + "_2", new Vector3(side * 1.6f, BossLocalY, 2.9f));
        }
        return root;
    }

    // ---------- Level 12: wave rush ----------
    static GameObject BuildWaveRush(GameObject enemyPrefab)
    {
        GameObject root = new GameObject(LevelName(12));
        AddBoss(enemyPrefab, root.transform, "Boss_1", new Vector3(-0.8f, BossLocalY, 2.2f));
        AddBoss(enemyPrefab, root.transform, "Boss_2", new Vector3(0.8f, BossLocalY, 2.2f));

        Transform spawnerRoot = NewChild(root.transform, "WaveSpawner_Rush", Vector3.zero);
        float[] xs = { -1.8f, 1.8f, -0.6f, 0.6f };
        Transform[] points = new Transform[xs.Length];
        for (int i = 0; i < xs.Length; i++)
            points[i] = NewChild(spawnerRoot, "SpawnPoint_0" + (i + 1), new Vector3(xs[i], BossLocalY, 3.0f));
        WaveSpawner spawner = spawnerRoot.gameObject.AddComponent<WaveSpawner>();
        RagdollEnemy enemy = enemyPrefab.GetComponent<RagdollEnemy>();
        spawner.waves = new[] { enemy, enemy, enemy, enemy };
        spawner.spawnPoints = points;
        spawner.delay = 0.4f;
        return root;
    }

    // ---------- Level 13: planes ----------
    static GameObject BuildPlanes(GameObject enemyPrefab, Material planeMaterial, Material propellerMaterial)
    {
        GameObject root = new GameObject(LevelName(13));
        Vector3[] lanes = { new Vector3(0f, 0.7f, 2.0f), new Vector3(0f, 1.7f, 3.0f), new Vector3(0f, 2.7f, 4.0f) };
        float[] speeds = { 1.3f, 1.0f, 0.8f };
        for (int i = 0; i < lanes.Length; i++)
        {
            Transform plane = NewChild(root.transform, "Plane_0" + (i + 1), lanes[i]);
            SimpleMotion flight = plane.gameObject.AddComponent<SimpleMotion>();
            flight.moveAxis = Vector3.right;
            flight.amount = 2.2f;
            flight.speed = speeds[i];
            // Alternate directions so the lanes cross each other.
            if (i % 2 == 1) flight.moveAxis = Vector3.left;

            AddPrimitive(PrimitiveType.Cube, "Fuselage", plane, new Vector3(0f, 0f, 0f), new Vector3(1.8f, 0.35f, 0.5f), planeMaterial);
            AddPrimitive(PrimitiveType.Cube, "Wings", plane, new Vector3(0f, 0.05f, 0f), new Vector3(0.55f, 0.08f, 2.4f), planeMaterial);
            AddPrimitive(PrimitiveType.Cube, "Tail", plane, new Vector3(-0.8f, 0.3f, 0f), new Vector3(0.3f, 0.45f, 0.08f), planeMaterial);
            Transform propeller = AddPrimitive(PrimitiveType.Cube, "Propeller", plane, new Vector3(0.93f, 0f, 0f), new Vector3(0.05f, 0.9f, 0.1f), propellerMaterial).transform;
            SimpleMotion spin = propeller.gameObject.AddComponent<SimpleMotion>();
            spin.amount = 0f;
            spin.spinDegreesPerSecond = new Vector3(1080f, 0f, 0f);

            // The boss surfs on top of the fuselage.
            AddBoss(enemyPrefab, plane, "Boss_" + (i + 1), new Vector3(0f, 0.2f, 0f));
        }
        return root;
    }

    // ---------- Level 14: held items ----------
    static GameObject BuildHeldItems(GameObject enemyPrefab, Material cupMaterial, Material phoneMaterial)
    {
        GameObject root = new GameObject(LevelName(14));
        float[] xs = { -1.65f, -0.55f, 0.55f, 1.65f };
        for (int i = 0; i < xs.Length; i++)
        {
            RagdollEnemy boss = AddBoss(enemyPrefab, root.transform, "Boss_" + (i + 1), new Vector3(xs[i], BossLocalY, i % 2 == 0 ? 2.2f : 2.9f));
            boss.hitsToKO = 2;
            Transform hand = FindRightHand(boss);
            bool cup = i % 2 == 0;
            GameObject item = cup
                ? AddPrimitive(PrimitiveType.Cylinder, "HeldCup", hand, Vector3.zero, new Vector3(0.09f, 0.06f, 0.09f), cupMaterial, true)
                : AddPrimitive(PrimitiveType.Cube, "HeldPhone", hand, Vector3.zero, new Vector3(0.08f, 0.15f, 0.02f), phoneMaterial, true);
            // Undo the hand's scale so the item keeps its intended world size.
            Vector3 lossy = hand.lossyScale;
            Vector3 local = item.transform.localScale;
            item.transform.localScale = new Vector3(local.x / lossy.x, local.y / lossy.y, local.z / lossy.z);
            item.transform.localPosition = hand.InverseTransformVector(Vector3.down * 0.06f);
            Rigidbody body = item.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.isKinematic = true;
            boss.heldItem = body;
        }
        return root;
    }

    // ---------- Level 15: UFOs ----------
    static GameObject BuildUfos(GameObject enemyPrefab, Material ufoMaterial, Material beamMaterial)
    {
        GameObject root = new GameObject(LevelName(15));
        Vector3[] spots = { new Vector3(-1.3f, 0f, 2.1f), new Vector3(1.3f, 0f, 2.1f), new Vector3(0f, 0f, 3.4f) };
        float[] amounts = { 0.85f, 0.85f, 0.45f };
        float[] speeds = { 0.8f, 0.8f, 1.1f };
        for (int i = 0; i < spots.Length; i++)
        {
            Transform ufo = NewChild(root.transform, "UFO_0" + (i + 1), spots[i]);
            SimpleMotion drift = ufo.gameObject.AddComponent<SimpleMotion>();
            drift.moveAxis = Vector3.right;
            drift.amount = amounts[i];
            drift.speed = speeds[i];

            AddPrimitive(PrimitiveType.Sphere, "Saucer", ufo, new Vector3(0f, 3.7f, 0f), new Vector3(1.5f, 0.3f, 1.5f), ufoMaterial);
            AddPrimitive(PrimitiveType.Sphere, "Dome", ufo, new Vector3(0f, 3.88f, 0f), new Vector3(0.6f, 0.35f, 0.6f), ufoMaterial);
            AddPrimitive(PrimitiveType.Cylinder, "Beam", ufo, new Vector3(0f, 2.05f, 0f), new Vector3(1.0f, 1.65f, 1.0f), beamMaterial);

            RagdollEnemy boss = AddBoss(enemyPrefab, ufo, "Boss_" + (i + 1), new Vector3(0f, 0.75f, 0f));
            SimpleMotion bob = boss.gameObject.AddComponent<SimpleMotion>();
            bob.moveAxis = Vector3.up;
            bob.amount = 0.2f;
            bob.speed = 2f + i * 0.4f;
            bob.stopWhenKO = boss;
            drift.stopWhenKO = null; // the UFO keeps drifting after its passenger is knocked out
        }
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

    static Transform FindRightHand(RagdollEnemy boss)
    {
        Animator animator = boss.animator != null ? boss.animator : boss.GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
        {
            Transform bone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (bone != null) return bone;
        }
        foreach (Transform t in boss.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant().Replace("_", "").Replace(".", "").Replace(" ", "");
            if (n.EndsWith("handr") || n.EndsWith("righthand") || n == "handright") return t;
        }
        throw new InvalidOperationException(boss.name + " has no right-hand bone for the held item.");
    }

    static GameObject AddPrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider = false)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        return part;
    }

    static Transform NewChild(Transform parent, string name, Vector3 localPosition)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        return child.transform;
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
            material.color = color;
        }
        if (transparent)
        {
            material.color = color;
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
