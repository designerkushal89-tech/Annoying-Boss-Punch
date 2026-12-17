using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

// Building blocks for level prefabs. All positions are level-local; the arena stage is an ellipse
// (radius 3.5 in x, 1.2 in z) centred at z 2.4 with its top at y 0.36. The camera sits at (0, 2.2, -7).
public static class LevelKit
{
    public const string PropsFolder = "Assets/_Game/Prefabs/Props";
    public const string EnemyPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    public const float BossScale = 1.1484771f;
    public const float BossLocalY = 0.3868431f;
    public const float StageTopY = 0.36f;

    public static GameObject EnemyPrefab;
    public static int EnemyLayer;
    static Material pipe, pad, kart, ice, iceShardMat, door, button, plane, propeller, cup, phone, ufo, beam, platform, crate, track;
    static GameObject iceShards;

    public static void Init()
    {
        EnemyLayer = LayerMask.NameToLayer("Enemy");
        EnemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        if (EnemyLayer < 0 || EnemyPrefab == null || EnemyPrefab.GetComponent<RagdollEnemy>() == null)
            throw new InvalidOperationException("Enemy layer or RagdollEnemy prefab is missing.");

        pipe = Mat("Mat_Pipe", new Color(0.16f, 0.62f, 0.24f));
        pad = Mat("Mat_Trampoline", new Color(0.15f, 0.45f, 0.95f));
        kart = Mat("Mat_Kart", new Color(0.9f, 0.12f, 0.12f));
        ice = Mat("Mat_Ice", new Color(0.62f, 0.88f, 1f, 0.45f), true);
        iceShardMat = Mat("Mat_IceShards", new Color(0.78f, 0.94f, 1f));
        door = Mat("Mat_DoorPanel", new Color(0.18f, 0.34f, 0.48f));
        button = Mat("Mat_DoorButton", new Color(1f, 0.72f, 0.08f));
        plane = Mat("Mat_Plane", new Color(0.95f, 0.95f, 0.95f));
        propeller = Mat("Mat_Propeller", new Color(0.15f, 0.15f, 0.15f));
        cup = Mat("Mat_Cup", new Color(0.95f, 0.9f, 0.8f));
        phone = Mat("Mat_Phone", new Color(0.08f, 0.08f, 0.1f));
        ufo = Mat("Mat_UFO", new Color(0.55f, 0.6f, 0.68f));
        beam = Mat("Mat_UFOBeam", new Color(0.55f, 1f, 0.45f, 0.3f), true);
        platform = Mat("Mat_FinalePlatform", new Color(0.55f, 0.55f, 0.6f));
        crate = Mat("Mat_Crate", new Color(0.62f, 0.42f, 0.22f));
        track = Mat("Mat_RunnerTrack", new Color(0.3f, 0.32f, 0.36f));
        iceShards = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/IceShards.prefab");
        if (iceShards == null) throw new InvalidOperationException("IceShards.prefab is missing (run Levels 7-10 setup first).");
    }

    // ---------- level root ----------
    // The level root being built, so a failed build can be cleaned out of the open scene.
    public static GameObject LastRoot;

    public static GameObject NewLevel(int number, string hint)
    {
        GameObject root = new GameObject("Level_" + number.ToString("00"));
        LastRoot = root;
        root.AddComponent<LevelHint>().hint = hint;
        return root;
    }

    // ---------- bosses ----------
    public static RagdollEnemy Boss(Transform parent, string name, Vector3 localPosition, int hitsToKO = 1, float scale = 1f)
    {
        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(EnemyPrefab, parent);
        boss.name = name;
        boss.transform.localPosition = localPosition;
        boss.transform.localRotation = Quaternion.identity;
        boss.transform.localScale = Vector3.one * BossScale * scale;
        RagdollEnemy enemy = boss.GetComponent<RagdollEnemy>();
        enemy.hitsToKO = hitsToKO;
        return enemy;
    }

    public static RagdollEnemy Ground(Transform root, string name, float x, float z, int hitsToKO = 1, float scale = 1f)
    {
        if (hitsToKO >= 2 || scale > 1.05f)
        {
            Transform spot = Child(root, name + "_Platform", new Vector3(x, 0f, z));
            Prim(PrimitiveType.Cylinder, "Plinth", spot, new Vector3(0f, StageTopY + 0.05f, 0f), new Vector3(1.1f * scale, 0.05f, 1.1f * scale), platform);
            return Boss(spot, name, new Vector3(0f, BossLocalY + 0.1f, 0f), hitsToKO, scale);
        }
        return Boss(root, name, new Vector3(x, BossLocalY, z), hitsToKO, scale);
    }

    // ---------- pop-up pipe ----------
    public static RagdollEnemy Pipe(Transform root, string name, float x, float z, float shown, float hidden, int hitsToKO = 1)
    {
        Transform pipeRoot = Child(root, "Pipe_" + name, new Vector3(x, 0f, z));
        Prim(PrimitiveType.Cylinder, "PipeVisual", pipeRoot, new Vector3(0f, StageTopY + 0.25f, 0f), new Vector3(1f, 0.25f, 1f), pipe);
        RagdollEnemy enemy = Boss(pipeRoot, name, new Vector3(0f, BossLocalY, 0f), hitsToKO);
        PopUpTarget popUp = pipeRoot.gameObject.AddComponent<PopUpTarget>();
        popUp.enemy = enemy;
        popUp.hiddenOffset = new Vector3(0f, -2.4f, 0f);
        popUp.shownTime = shown;
        popUp.hiddenTime = hidden;
        popUp.moveTime = 0.2f;
        return enemy;
    }

    // ---------- trampoline ----------
    public static RagdollEnemy Trampoline(Transform root, string name, float x, float z, float height, float speed, int hitsToKO = 1, float scale = 1f)
    {
        Transform spot = Child(root, "Trampoline_" + name, new Vector3(x, 0f, z));
        Prim(PrimitiveType.Cylinder, "Pad", spot, new Vector3(0f, StageTopY + 0.03f, 0f), new Vector3(0.95f * scale, 0.03f, 0.95f * scale), pad);
        RagdollEnemy enemy = Boss(spot, name, new Vector3(0f, BossLocalY, 0f), hitsToKO, scale);
        Bounce(enemy.gameObject, Vector3.up, height, speed, true, enemy);
        return enemy;
    }

    // ---------- karts ----------
    public static RagdollEnemy[] Karts(Transform root, int count, float speed, float radiusX = 2.2f, float radiusZ = 0.75f, float centerZ = 2.4f, int armoredDrivers = 0, bool icedDrivers = false)
    {
        Transform trackRoot = Child(root, "KartTrack", Vector3.zero);
        const int pointCount = 8;
        Transform[] points = new Transform[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            float angle = i * Mathf.PI * 2f / pointCount;
            points[i] = Child(trackRoot, "Point_0" + (i + 1), new Vector3(Mathf.Cos(angle) * radiusX, 0f, centerZ + Mathf.Sin(angle) * radiusZ));
        }

        RagdollEnemy[] drivers = new RagdollEnemy[count];
        for (int i = 0; i < count; i++)
        {
            int start = Mathf.RoundToInt(i * pointCount / (float)count) % pointCount;
            Transform kartRoot = Child(root, "Kart_0" + (i + 1), points[start].localPosition);
            Prim(PrimitiveType.Cube, "KartBody", kartRoot, new Vector3(0f, StageTopY + 0.2f, 0f), new Vector3(0.8f, 0.35f, 1.2f), kart);
            drivers[i] = Boss(kartRoot, "Boss_Kart_0" + (i + 1), new Vector3(0f, BossLocalY, 0f), i < armoredDrivers ? 2 : 1);
            if (icedDrivers) Ice(kartRoot, drivers[i]);
            PathMover mover = kartRoot.gameObject.AddComponent<PathMover>();
            mover.points = points;
            mover.speed = speed * (1f + 0.08f * (i % 3));
            mover.startPoint = start;
        }
        return drivers;
    }

    // ---------- ice block ----------
    public static void Ice(Transform parent, RagdollEnemy enemy)
    {
        Bounds bounds = RendererBounds(enemy.gameObject);
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = "IceBlock_" + enemy.name;
        block.layer = EnemyLayer;
        block.transform.SetParent(parent, false);
        Vector3 size = bounds.size + new Vector3(0.15f, 0.1f, 0.15f);
        size.x = Mathf.Min(size.x, 1.15f);
        size.z = Mathf.Min(size.z, 0.9f);
        block.transform.position = bounds.center;
        Vector3 lossy = parent.lossyScale;
        block.transform.localScale = new Vector3(size.x / lossy.x, size.y / lossy.y, size.z / lossy.z);
        block.GetComponent<Renderer>().sharedMaterial = ice;
        BreakableShell shell = block.AddComponent<BreakableShell>();
        shell.shardsPrefab = iceShards;
        shell.explosionForce = 3f;
    }

    public static RagdollEnemy IcedGround(Transform root, string name, float x, float z, int hitsToKO = 1)
    {
        RagdollEnemy enemy = Ground(root, name, x, z, hitsToKO);
        Ice(enemy.transform.parent, enemy);
        return enemy;
    }

    // ---------- doors and buttons ----------
    // A wall from xMin to xMax at depth z, hinged on the hingeLeft side, swinging back (away from the camera).
    public static DoorHinge Wall(Transform root, string name, float xMin, float xMax, float z, bool hingeLeft)
    {
        float width = xMax - xMin;
        float hingeX = hingeLeft ? xMin : xMax;
        Transform hingeTransform = Child(root, "Wall_" + name, new Vector3(hingeX, 0f, z));
        hingeTransform.gameObject.layer = EnemyLayer;
        DoorHinge hinge = hingeTransform.gameObject.AddComponent<DoorHinge>();
        hinge.axis = Vector3.up;
        hinge.angle = hingeLeft ? -90f : 90f;
        hinge.time = 0.4f;
        GameObject panel = Prim(PrimitiveType.Cube, "Panel", hingeTransform, new Vector3((hingeLeft ? 1f : -1f) * width * 0.5f, StageTopY + 1.3f, 0f), new Vector3(width, 2.6f, 0.22f), door, true);
        panel.layer = EnemyLayer;
        return hinge;
    }

    // A crate whose front panel drops toward the camera when opened; the boss waits inside.
    public static DoorHinge Crate(Transform root, string name, float x, float z, int hitsToKO = 1)
    {
        Transform crateRoot = Child(root, "Crate_" + name, new Vector3(x, 0f, z));
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject wall = Prim(PrimitiveType.Cube, side < 0 ? "WallLeft" : "WallRight", crateRoot, new Vector3(side * 0.58f, StageTopY + 1.35f, 0f), new Vector3(0.12f, 2.7f, 1.0f), crate, true);
            wall.layer = EnemyLayer;
        }
        Boss(crateRoot, name, new Vector3(0f, BossLocalY, 0.05f), hitsToKO);
        Transform hingeTransform = Child(crateRoot, "FrontHinge", new Vector3(0f, StageTopY, -0.5f));
        hingeTransform.gameObject.layer = EnemyLayer;
        DoorHinge hinge = hingeTransform.gameObject.AddComponent<DoorHinge>();
        hinge.axis = Vector3.right;
        hinge.angle = -90f;
        hinge.time = 0.35f;
        GameObject front = Prim(PrimitiveType.Cube, "FrontPanel", hingeTransform, new Vector3(0f, 1.35f, 0f), new Vector3(1.28f, 2.7f, 0.12f), crate, true);
        front.layer = EnemyLayer;
        return hinge;
    }

    // A pod with a lid hinged at the top that swings up and out.
    public static DoorHinge Pod(Transform root, string name, float x, float z, int hitsToKO = 1)
    {
        Transform podRoot = Child(root, "Pod_" + name, new Vector3(x, 0f, z));
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject wall = Prim(PrimitiveType.Cube, side < 0 ? "WallLeft" : "WallRight", podRoot, new Vector3(side * 0.58f, StageTopY + 1.35f, 0f), new Vector3(0.12f, 2.7f, 1.0f), platform, true);
            wall.layer = EnemyLayer;
        }
        Boss(podRoot, name, new Vector3(0f, BossLocalY, 0.05f), hitsToKO);
        Transform hingeTransform = Child(podRoot, "LidHinge", new Vector3(0f, StageTopY + 2.7f, -0.5f));
        hingeTransform.gameObject.layer = EnemyLayer;
        DoorHinge hinge = hingeTransform.gameObject.AddComponent<DoorHinge>();
        hinge.axis = Vector3.right;
        hinge.angle = 110f;
        hinge.time = 0.4f;
        GameObject lid = Prim(PrimitiveType.Cube, "Lid", hingeTransform, new Vector3(0f, -1.35f, 0f), new Vector3(1.28f, 2.7f, 0.12f), crate, true);
        lid.layer = EnemyLayer;
        return hinge;
    }

    public static ButtonTrigger Button(Transform root, string name, Vector3 localPosition, params DoorHinge[] opens)
    {
        GameObject buttonObject = Prim(PrimitiveType.Cube, "Button_" + name, root, localPosition, new Vector3(0.38f, 0.38f, 0.22f), button, true);
        buttonObject.layer = EnemyLayer;
        ButtonTrigger trigger = buttonObject.AddComponent<ButtonTrigger>();
        trigger.buttonRenderer = buttonObject.GetComponent<Renderer>();
        if (trigger.onPressed == null) trigger.onPressed = new UnityEvent();
        foreach (DoorHinge hinge in opens) UnityEventTools.AddPersistentListener(trigger.onPressed, hinge.Open);
        return trigger;
    }

    // ---------- flying things ----------
    public static RagdollEnemy Plane(Transform root, string name, float y, float z, float speed, bool leftFirst, float range = 2.2f)
    {
        Transform planeRoot = Child(root, "Plane_" + name, new Vector3(0f, y, z));
        Bounce(planeRoot.gameObject, leftFirst ? Vector3.left : Vector3.right, range, speed, false, null);
        Prim(PrimitiveType.Cube, "Fuselage", planeRoot, Vector3.zero, new Vector3(1.8f, 0.35f, 0.5f), plane);
        Prim(PrimitiveType.Cube, "Wings", planeRoot, new Vector3(0f, 0.05f, 0f), new Vector3(0.55f, 0.08f, 2.4f), plane);
        Prim(PrimitiveType.Cube, "Tail", planeRoot, new Vector3(-0.8f, 0.3f, 0f), new Vector3(0.3f, 0.45f, 0.08f), plane);
        GameObject prop = Prim(PrimitiveType.Cube, "Propeller", planeRoot, new Vector3(0.93f, 0f, 0f), new Vector3(0.05f, 0.9f, 0.1f), propeller);
        SimpleMotion spin = prop.AddComponent<SimpleMotion>();
        spin.amount = 0f;
        spin.spinDegreesPerSecond = new Vector3(1080f, 0f, 0f);
        return Boss(planeRoot, name, new Vector3(0f, 0.2f, 0f));
    }

    public static RagdollEnemy Ufo(Transform root, string name, float x, float z, float drift, float speed, int hitsToKO = 1, float scale = 1f)
    {
        Transform ufoRoot = Child(root, "UFO_" + name, new Vector3(x, 0f, z));
        Bounce(ufoRoot.gameObject, Vector3.right, drift, speed, false, null);
        float top = 3.7f + (scale - 1f) * 2f;
        Prim(PrimitiveType.Sphere, "Saucer", ufoRoot, new Vector3(0f, top, 0f), new Vector3(1.5f * scale, 0.3f, 1.5f * scale), ufo);
        Prim(PrimitiveType.Sphere, "Dome", ufoRoot, new Vector3(0f, top + 0.18f, 0f), new Vector3(0.6f * scale, 0.35f, 0.6f * scale), ufo);
        Prim(PrimitiveType.Cylinder, "Beam", ufoRoot, new Vector3(0f, top * 0.55f, 0f), new Vector3(1f * scale, top * 0.45f, 1f * scale), beam);
        RagdollEnemy enemy = Boss(ufoRoot, name, new Vector3(0f, 0.75f, 0f), hitsToKO, scale);
        Bounce(enemy.gameObject, Vector3.up, 0.2f, 2f + x * 0.1f, false, enemy);
        return enemy;
    }

    public static RagdollEnemy Flyer(Transform root, string name, float x, float y, float z, float drift, float speed)
    {
        Transform flyerRoot = Child(root, "Flyer_" + name, new Vector3(x, y, z));
        Bounce(flyerRoot.gameObject, Vector3.right, drift, speed, false, null);
        Prim(PrimitiveType.Cube, "HoverBoard", flyerRoot, new Vector3(0f, -0.05f, 0f), new Vector3(0.9f, 0.08f, 0.5f), propeller);
        RagdollEnemy enemy = Boss(flyerRoot, name, Vector3.zero);
        Bounce(enemy.gameObject, Vector3.up, 0.25f, 2.4f, false, enemy);
        return enemy;
    }

    // ---------- held item ----------
    public static void Held(RagdollEnemy enemy, bool isCup)
    {
        if (enemy.hitsToKO < 2) enemy.hitsToKO = 2;
        Transform hand = RightHand(enemy);
        GameObject item = isCup
            ? Prim(PrimitiveType.Cylinder, "HeldCup", hand, Vector3.zero, new Vector3(0.09f, 0.06f, 0.09f), cup, true)
            : Prim(PrimitiveType.Cube, "HeldPhone", hand, Vector3.zero, new Vector3(0.08f, 0.15f, 0.02f), phone, true);
        Vector3 lossy = hand.lossyScale;
        Vector3 local = item.transform.localScale;
        item.transform.localScale = new Vector3(local.x / lossy.x, local.y / lossy.y, local.z / lossy.z);
        item.transform.localPosition = hand.InverseTransformVector(Vector3.down * 0.06f);
        Rigidbody body = item.AddComponent<Rigidbody>();
        body.mass = 0.2f;
        body.isKinematic = true;
        enemy.heldItem = body;
    }

    // ---------- waves ----------
    public static WaveSpawner Waves(Transform root, string name, int count, bool parachute, float delay, params Vector2[] spots)
    {
        Transform spawnerRoot = Child(root, "WaveSpawner_" + name, Vector3.zero);
        Transform[] points = new Transform[spots.Length];
        for (int i = 0; i < spots.Length; i++)
            points[i] = Child(spawnerRoot, "SpawnPoint_0" + (i + 1), new Vector3(spots[i].x, BossLocalY, spots[i].y));
        WaveSpawner spawner = spawnerRoot.gameObject.AddComponent<WaveSpawner>();
        RagdollEnemy enemy = EnemyPrefab.GetComponent<RagdollEnemy>();
        spawner.waves = new RagdollEnemy[count];
        for (int i = 0; i < count; i++) spawner.waves[i] = enemy;
        spawner.spawnPoints = points;
        spawner.delay = delay;
        spawner.parachute = parachute;
        spawner.dropHeight = 5f;
        spawner.dropTime = 1.8f;
        return spawner;
    }

    // ---------- runner ----------
    public static void RunnerTrack(Transform root, float startZ, float endZ, float width)
    {
        float length = endZ - startZ;
        GameObject floor = Prim(PrimitiveType.Cube, "RunnerTrack", root, new Vector3(0f, StageTopY * 0.5f, startZ + length * 0.5f), new Vector3(width, StageTopY, length), track, true);
        floor.isStatic = false;
        Transform railRoot = Child(root, "CameraRail", Vector3.zero);
        CameraRail rail = railRoot.gameObject.AddComponent<CameraRail>();
        rail.speed = 3f;
        rail.distance = length - 8f;
        rail.waitForEnemies = true;
        rail.holdDistance = 7f;
        root.gameObject.AddComponent<HideSceneObjectsWhileActive>().objectNames = new[] { "Arena_Backdrop" };
    }

    // ---------- helpers ----------
    public static void Bounce(GameObject target, Vector3 axis, float amount, float speed, bool bounce, RagdollEnemy stopWhenKO)
    {
        SimpleMotion motion = target.AddComponent<SimpleMotion>();
        motion.moveAxis = axis;
        motion.amount = amount;
        motion.speed = speed;
        motion.bounce = bounce;
        motion.stopWhenKO = stopWhenKO;
    }

    public static Transform Child(Transform parent, string name, Vector3 localPosition)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        return child.transform;
    }

    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider = false)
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

    static Transform RightHand(RagdollEnemy enemy)
    {
        Animator animator = enemy.animator != null ? enemy.animator : enemy.GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
        {
            Transform bone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (bone != null) return bone;
        }
        foreach (Transform t in enemy.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant().Replace("_", "").Replace(".", "").Replace(" ", "");
            if (n.EndsWith("handr") || n.EndsWith("righthand") || n == "handright") return t;
        }
        throw new InvalidOperationException(enemy.name + " has no right-hand bone for the held item.");
    }

    static Bounds RendererBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new InvalidOperationException(target.name + " has no renderers to size the ice block.");
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static Material Mat(string name, Color color, bool transparent = false)
    {
        string path = PropsFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) throw new InvalidOperationException("Could not find a supported shader for " + path);
        material = new Material(shader) { color = color };
        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
