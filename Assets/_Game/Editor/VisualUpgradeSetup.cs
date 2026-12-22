using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Visual upgrade of Prototype.unity, following Design/Mockups:
//  1. Glove: the sphere becomes the cartoon boxing glove model (Art/Models/Glove/BoxingGlove.obj, original CC0 mesh
//     from Design/AssetScripts/make_glove.py) with a white band; skins tint only the glove material.
//  2. Arm: a tapered, rounded forearm mesh in a brighter skin tone instead of the straight cylinder.
//  3. Office: windows with sky, baseboard and pictures on the back wall; brighter, warmer light.
//  4. Themes: 13 more backdrops built from primitives, generated textures and CC0 props (Kenney, KayKit), one per
//     level group as in Design/Mockups/Levels. LevelThemeController on _Managers switches them per level.
// Nothing built here has colliders, so knocked-out bosses fly through the scenery.
// Backs up the scene to ProjectBackups/VisualUpgrade_<time>; report Logs/VisualUpgradeSetup.txt; theme previews
// Logs/Theme_XX_<name>.png. Runs once when ProjectSettings/VisualUpgradeSetup.pending exists, or from the menu.
[InitializeOnLoad]
public static class VisualUpgradeSetup
{
    const string PendingFileName = "VisualUpgradeSetup.pending";
    const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";
    const string GloveModelPath = "Assets/_Game/Art/Models/Glove/BoxingGlove.obj";
    const string ArtFolder = "Assets/_Game/Art";
    const string ThemeFolder = "Assets/_Game/Art/Environment/Themes";
    const string ThemeMaterialFolder = "Assets/_Game/Art/Materials/Themes";
    const string KenneyFolder = "Assets/_Game/Art/Environment/Office";
    const string KayKitFolder = "Assets/_Game/Art/Environment/KayKit";
    const float GloveWidth = 0.46f;

    static readonly StringBuilder report = new StringBuilder();
    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    // Level -> theme, from the concept images (levels 1-11 have none and stay in the office).
    enum T { Office, Sky, Rooftop, Street, Restroom, Gym, Snow, Home, Palace, Station, Stage, Sea, Mountain, Desert }

    static readonly T[] LevelThemes =
    {
        T.Office, T.Office, T.Office, T.Office, T.Office, T.Office, T.Office, T.Office, T.Office, T.Office,      // 1-10
        T.Office, T.Office, T.Sky, T.Office, T.Rooftop, T.Rooftop, T.Rooftop, T.Restroom, T.Gym, T.Rooftop,    // 11-20
        T.Rooftop, T.Street, T.Restroom, T.Snow, T.Home, T.Office, T.Palace, T.Sky, T.Sky, T.Station,          // 21-30
        T.Home, T.Stage, T.Sky, T.Sea, T.Home, T.Office, T.Home, T.Street, T.Sea, T.Stage,                     // 31-40
        T.Sky, T.Sky, T.Sky, T.Office, T.Mountain, T.Sky, T.Desert, T.Sky, T.Sky, T.Sky                        // 41-50
    };

    static VisualUpgradeSetup()
    {
        string pending = Path.Combine(ProjectRoot, "ProjectSettings", PendingFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (string other in Directory.GetFiles(Path.Combine(ProjectRoot, "ProjectSettings"), "*.pending"))
                if (Path.GetFileName(other) != PendingFileName) return;   // let other queued jobs run first
            File.Delete(pending);
            Run();
        };
    }

    [MenuItem("Annoying Boss Punch/13. Visual Upgrade (glove, arm, office, level themes)")]
    public static void Run()
    {
        report.Clear();
        report.AppendLine("Visual upgrade " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Directory.CreateDirectory(Path.Combine(ProjectRoot, "Logs"));
        try
        {
            AssetDatabase.Refresh();
            BackupScene();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            PunchController punch = Object.FindFirstObjectByType<PunchController>();
            if (punch == null) throw new InvalidOperationException("PunchController not found in " + ScenePath);

            InstallGlove(punch);
            UpgradeArm(punch);
            Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null) { sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.55f; }
            GameObject backdrop = roots.FirstOrDefault(r => r.name == "Arena_Backdrop");
            GameObject ground = roots.FirstOrDefault(r => r.name == "Ground");
            float wallZ = UpgradeOffice(backdrop);
            LevelThemeController themes = BuildThemes(scene, punch.gameObject, backdrop, ground, sun, wallZ);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            RenderPreviews(themes, punch);
            themes.Apply(0);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("RESULT: OK");
        }
        catch (Exception exception)
        {
            report.AppendLine("RESULT: FAILED " + exception);
            Debug.LogException(exception);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "VisualUpgradeSetup.txt"), report.ToString());
        Debug.Log("[VisualUpgrade] " + report.ToString().Replace("\n", " | "));
    }

    static void BackupScene()
    {
        string folder = Path.Combine(ProjectRoot, "ProjectBackups", "VisualUpgrade_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(ProjectRoot, ScenePath), Path.Combine(folder, "Prototype.unity"));
        report.AppendLine("Scene backup: " + folder);
    }

    // =====================================================================================================
    // 1. Glove
    // =====================================================================================================
    static void InstallGlove(PunchController punch)
    {
        AssetDatabase.ImportAsset(GloveModelPath, ImportAssetOptions.ForceSynchronousImport);
        ModelImporter importer = AssetImporter.GetAtPath(GloveModelPath) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("Missing model " + GloveModelPath);
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importNormals != ModelImporterNormals.Import)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.addCollider = false;
            importer.SaveAndReimport();
        }

        Transform glove = punch.glove;
        Material main = null;
        Renderer oldRenderer = glove.GetComponent<Renderer>();
        if (oldRenderer != null) main = oldRenderer.sharedMaterial;
        if (main == null) main = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/Materials/Mat_PrototypeGlove.mat");
        if (main == null) main = Mat("Mat_PrototypeGlove", new Color(0.88f, 0.06f, 0.06f), 0.45f, ArtFolder + "/Materials");
        main.SetFloat("_Smoothness", 0.5f);
        Material band = Mat("Mat_GloveBand", new Color(0.97f, 0.97f, 0.97f), 0.5f, ArtFolder + "/Materials");

        Transform old = glove.Find("GloveModel");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        if (oldRenderer != null) Object.DestroyImmediate(oldRenderer);
        MeshFilter oldFilter = glove.GetComponent<MeshFilter>();
        if (oldFilter != null) Object.DestroyImmediate(oldFilter);
        glove.localScale = Vector3.one;

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(GloveModelPath);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, glove);
        model.name = "GloveModel";
        model.transform.localPosition = new Vector3(0f, 0f, 0.04f);
        model.transform.localRotation = Quaternion.Euler(0f, -8f, -18f);   // thumb up and in, like the mockup glove
        MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
        MeshRenderer renderer = model.GetComponentInChildren<MeshRenderer>();
        if (filter == null || renderer == null || filter.sharedMesh == null) throw new InvalidOperationException("Glove model has no mesh");
        Mesh mesh = filter.sharedMesh;
        float width = mesh.bounds.size.x * Mathf.Abs(filter.transform.localScale.x);
        model.transform.localScale = Vector3.one * (width > 0.0001f ? GloveWidth / width : 1f);
        int largest = 0;
        for (int i = 0; i < mesh.subMeshCount; i++)
            if (mesh.GetSubMesh(i).indexCount > mesh.GetSubMesh(largest).indexCount) largest = i;
        Material[] materials = new Material[mesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++) materials[i] = i == largest ? main : band;
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        report.AppendLine("Glove: " + mesh.vertexCount + " verts, " + mesh.subMeshCount + " submeshes, scale x" + model.transform.localScale.x.ToString("0.###"));
    }

    // =====================================================================================================
    // 2. Arm
    // =====================================================================================================
    static void UpgradeArm(PunchController punch)
    {
        Transform arm = punch.arm;
        MeshFilter filter = arm.GetComponent<MeshFilter>();
        MeshRenderer renderer = arm.GetComponent<MeshRenderer>();
        if (filter == null || renderer == null) { report.AppendLine("Arm: no mesh, skipped"); return; }

        string path = ArtFolder + "/Models/StretchArm_Forearm.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = "StretchArm_Forearm" };
            AssetDatabase.CreateAsset(mesh, path);
        }
        BuildForearm(mesh);
        EditorUtility.SetDirty(mesh);
        filter.sharedMesh = mesh;
        Vector3 s = arm.localScale;
        arm.localScale = new Vector3(0.22f, 0.2f, s.z);   // z is the stretch length, set by PunchController
        Material skin = renderer.sharedMaterial;
        if (skin == null) skin = Mat("Mat_PrototypeArm", Color.white, 0.3f, ArtFolder + "/Materials");
        skin.SetColor("_BaseColor", new Color(1f, 0.8f, 0.66f));
        skin.SetFloat("_Smoothness", 0.32f);
        EditorUtility.SetDirty(skin);
        renderer.sharedMaterial = skin;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        // Rest pose like the mockups: the forearm rises from the bottom-right corner towards the bosses, so the
        // glove shows its side instead of pointing straight away from the camera. PunchController returns here.
        punch.armPivot.localRotation = Quaternion.Euler(-16f, -24f, 0f);
        report.AppendLine("Arm: tapered forearm mesh, skin colour brightened, rest pose tilted up and in");
    }

    // Unit-length forearm along +Z (0 = elbow end near the camera, 1 = wrist inside the glove cuff),
    // radius 0.5 at the elbow narrowing to 0.4 at the wrist, slightly flattened, with a rounded elbow cap.
    static void BuildForearm(Mesh mesh)
    {
        const int sides = 28, rings = 10;
        List<Vector3> v = new List<Vector3>();
        List<Vector3> n = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float z = (float)r / rings;
            float radius = Mathf.Lerp(0.5f, 0.4f, z) * (1f + 0.06f * Mathf.Sin(z * Mathf.PI));
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.88f, 0f);
                v.Add(dir * radius + new Vector3(0f, 0f, z));
                n.Add(new Vector3(dir.x, dir.y / 0.88f, 0.08f).normalized);
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                int a = r * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        // Elbow cap (faces -Z, towards the camera side).
        int center = v.Count;
        v.Add(new Vector3(0f, 0f, -0.08f));
        n.Add(Vector3.back);
        for (int s = 0; s < sides; s++) tris.AddRange(new[] { center, s + 1, s });
        mesh.Clear();
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    // =====================================================================================================
    // 3. Office
    // =====================================================================================================
    static float UpgradeOffice(GameObject backdrop)
    {
        if (backdrop == null) { report.AppendLine("Office: Arena_Backdrop not found"); return 8f; }
        Transform wall = backdrop.transform.Find("BackWall");
        if (wall == null && backdrop.GetComponent<Renderer>() != null) wall = backdrop.transform;
        if (wall == null) { report.AppendLine("Office: BackWall not found"); return 8f; }
        Bounds b = wall.GetComponent<Renderer>().bounds;
        Transform old = backdrop.transform.Find("OfficeDetails");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform details = new GameObject("OfficeDetails").transform;
        details.SetParent(backdrop.transform, false);

        float z = b.min.z - 0.03f;
        float floorY = 0f;
        Material frame = Mat("Office_WindowFrame", new Color(0.96f, 0.98f, 1f), 0.4f);
        Material glass = Unlit("Office_WindowSky", new Color(0.72f, 0.88f, 1f));
        Material city = Unlit("Office_WindowCity", new Color(0.55f, 0.72f, 0.92f));
        Material baseboard = Mat("Office_Baseboard", new Color(0.32f, 0.45f, 0.7f), 0.2f);
        Material picture = Mat("Office_Picture", new Color(1f, 0.83f, 0.3f), 0.2f);
        Material pictureArt = Unlit("Office_PictureArt", new Color(0.4f, 0.75f, 0.55f));

        // Three tall windows with a city skyline at the bottom of each pane.
        float width = Mathf.Min(b.size.x * 0.85f, 18f);
        float[] xs = { -width / 3f, 0f, width / 3f };
        foreach (float x in xs)
        {
            Vector3 c = new Vector3(b.center.x + x, floorY + 3.6f, z);
            Box(details, "WindowFrame", c, new Vector3(3.4f, 3.1f, 0.06f), frame);
            Box(details, "WindowSky", c + new Vector3(0f, 0f, -0.04f), new Vector3(3.1f, 2.8f, 0.02f), glass);
            for (int i = 0; i < 5; i++)
            {
                float h = 0.4f + 0.25f * ((i * 7 + Mathf.Abs((int)x)) % 4);
                Box(details, "City", c + new Vector3(-1.25f + i * 0.62f, -1.4f + h / 2f, -0.06f), new Vector3(0.5f, h, 0.02f), city);
            }
            Box(details, "Mullion", c + new Vector3(0f, 0f, -0.08f), new Vector3(0.08f, 2.8f, 0.03f), frame);
            Box(details, "Transom", c + new Vector3(0f, 0.2f, -0.08f), new Vector3(3.1f, 0.08f, 0.03f), frame);
        }
        Box(details, "Baseboard", new Vector3(b.center.x, floorY + 0.15f, z - 0.02f), new Vector3(b.size.x, 0.3f, 0.05f), baseboard);
        // Two framed pictures between the windows.
        foreach (float x in new[] { -width / 6f, width / 6f })
        {
            Vector3 c = new Vector3(b.center.x + x, floorY + 3.9f, z - 0.02f);
            Box(details, "PictureFrame", c, new Vector3(0.9f, 1.1f, 0.05f), picture);
            Box(details, "PictureArt", c + new Vector3(0f, 0f, -0.03f), new Vector3(0.7f, 0.9f, 0.02f), pictureArt);
        }
        report.AppendLine("Office: windows and pictures on the back wall (wall front z " + b.min.z.ToString("0.0") + ")");
        return b.min.z;
    }

    // =====================================================================================================
    // 4. Themes
    // =====================================================================================================
    static LevelThemeController BuildThemes(Scene scene, GameObject managers, GameObject officeBackdrop, GameObject ground, Light sun, float wallZ)
    {
        GameObject old = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Themes");
        if (old != null) Object.DestroyImmediate(old);
        Transform rootT = new GameObject("Themes").transform;
        SceneManager.MoveGameObjectToScene(rootT.gameObject, scene);

        var list = new List<LevelThemeController.Theme>();
        foreach (T t in Enum.GetValues(typeof(T)))
        {
            LevelThemeController.Theme theme = new LevelThemeController.Theme { name = t.ToString() };
            if (t == T.Office)
            {
                theme.useSceneGround = true;
                theme.sky = new Color(0.55f, 0.77f, 0.98f);
                theme.sunIntensity = 1.3f;
            }
            else
            {
                Transform root = new GameObject("Theme_" + t).transform;
                root.SetParent(rootT, false);
                theme.root = root.gameObject;
                try { Build(t, root, theme, wallZ); }
                catch (Exception e) { report.AppendLine("Theme " + t + " FAILED: " + e.Message); throw; }
                StripColliders(root);
                report.AppendLine("Theme " + t + ": " + root.GetComponentsInChildren<Renderer>(true).Length + " renderers");
            }
            list.Add(theme);
        }

        LevelThemeController controller = managers.GetComponent<LevelThemeController>();
        if (controller == null) controller = managers.AddComponent<LevelThemeController>();
        controller.themes = list.ToArray();
        controller.levelThemes = LevelThemes.Select(t => (int)t).ToArray();
        controller.officeBackdrop = officeBackdrop;
        controller.sceneGround = ground != null ? ground.GetComponent<Renderer>() : null;
        controller.sun = sun;
        controller.cam = managers.GetComponent<PunchController>().cam;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    static void Build(T t, Transform root, LevelThemeController.Theme theme, float wallZ)
    {
        switch (t)
        {
            case T.Sky: Sky(root, theme); break;
            case T.Rooftop: Rooftop(root, theme); break;
            case T.Street: Street(root, theme); break;
            case T.Restroom: Restroom(root, theme, wallZ); break;
            case T.Gym: Gym(root, theme, wallZ); break;
            case T.Snow: Snow(root, theme); break;
            case T.Home: Home(root, theme, wallZ); break;
            case T.Palace: Palace(root, theme, wallZ); break;
            case T.Station: Station(root, theme, wallZ); break;
            case T.Stage: Stage(root, theme, wallZ); break;
            case T.Sea: Sea(root, theme); break;
            case T.Mountain: Mountain(root, theme); break;
            case T.Desert: Desert(root, theme); break;
        }
    }

    // ---------- outdoor ----------
    static void Sky(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.52f, 0.78f, 1f);
        th.fogStart = 40f; th.fogEnd = 120f;
        Floor(r, "Sky", TileTexture("Floor_SkyTiles", new Color(0.45f, 0.7f, 1f), new Color(0.88f, 0.95f, 1f), 128, 3), 1f, 0.35f);
        Material cloud = Mat("Sky_Cloud", Color.white, 0.1f);
        Vector3[] spots = { new Vector3(-14f, 9f, 34f), new Vector3(-4f, 12f, 42f), new Vector3(9f, 10f, 36f), new Vector3(20f, 13f, 46f), new Vector3(-24f, 12f, 48f), new Vector3(2f, 7f, 30f) };
        foreach (Vector3 p in spots) Cloud(r, p, cloud, 1f + Mathf.Abs(p.x) * 0.02f);
    }

    static void Rooftop(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.56f, 0.78f, 0.98f);
        Floor(r, "Rooftop", TileTexture("Floor_Concrete", new Color(0.66f, 0.69f, 0.74f), new Color(0.56f, 0.58f, 0.63f), 128, 2), 2f, 0.15f);
        Skyline(r, 26f, 46f, 22, 7);
        Material rail = Mat("Roof_Rail", new Color(0.82f, 0.85f, 0.9f), 0.5f);
        for (float x = -22f; x <= 22f; x += 2f) Box(r, "RailPost", new Vector3(x, 0.55f, 14f), new Vector3(0.08f, 1.1f, 0.08f), rail);
        Box(r, "RailTop", new Vector3(0f, 1.1f, 14f), new Vector3(44f, 0.1f, 0.1f), rail);
        Box(r, "RailMid", new Vector3(0f, 0.6f, 14f), new Vector3(44f, 0.06f, 0.06f), rail);
        Material crate = Mat("Roof_Crate", new Color(0.72f, 0.5f, 0.28f), 0.15f);
        Box(r, "Crate", new Vector3(-7f, 0.45f, 6f), Vector3.one * 0.9f, crate);
        Box(r, "Crate", new Vector3(-7.9f, 0.4f, 6.4f), Vector3.one * 0.8f, crate, 20f);
        Box(r, "Crate", new Vector3(-7.3f, 1.25f, 6.2f), Vector3.one * 0.7f, crate, -12f);
        Material barrel = Mat("Roof_Barrel", new Color(0.85f, 0.18f, 0.15f), 0.4f);
        Cyl(r, "Barrel", new Vector3(7.2f, 0.5f, 6.5f), new Vector3(0.6f, 0.5f, 0.6f), barrel);
        Cyl(r, "Barrel", new Vector3(7.9f, 0.5f, 7f), new Vector3(0.6f, 0.5f, 0.6f), Mat("Roof_BarrelBlue", new Color(0.2f, 0.45f, 0.85f), 0.4f));
        Barrier(r, new Vector3(5.5f, 0f, 5.5f), 0f);
        Barrier(r, new Vector3(-5.3f, 0f, 5.2f), 0f);
        // Construction crane on the left.
        Material yellow = Mat("Roof_Crane", new Color(1f, 0.74f, 0.1f), 0.3f);
        Box(r, "CraneMast", new Vector3(-16f, 9f, 24f), new Vector3(1f, 18f, 1f), yellow);
        Box(r, "CraneJib", new Vector3(-10f, 17.5f, 24f), new Vector3(14f, 0.8f, 0.8f), yellow);
        Box(r, "CraneHook", new Vector3(-5f, 14.5f, 24f), new Vector3(0.1f, 5f, 0.1f), Mat("Roof_Cable", new Color(0.2f, 0.2f, 0.22f), 0.2f));
        Box(r, "CraneLoad", new Vector3(-5f, 11.8f, 24f), new Vector3(1.6f, 1.2f, 1.6f), crate);
        Material vent = Mat("Roof_Vent", new Color(0.75f, 0.78f, 0.82f), 0.6f);
        Cyl(r, "Vent", new Vector3(10f, 0.8f, 10f), new Vector3(1.2f, 0.8f, 1.2f), vent);
        Box(r, "AC", new Vector3(-11f, 0.7f, 10f), new Vector3(2f, 1.4f, 1.4f), vent);
    }

    static void Street(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.58f, 0.8f, 1f);
        Floor(r, "Asphalt", StreetTexture(), 1f, 0.1f, 8f);
        Material sidewalk = Mat("Street_Sidewalk", new Color(0.78f, 0.78f, 0.8f), 0.15f);
        Box(r, "SidewalkBack", new Vector3(0f, 0.08f, 13f), new Vector3(80f, 0.16f, 4f), sidewalk);
        Color[] shopColors = { new Color(0.95f, 0.55f, 0.45f), new Color(0.98f, 0.85f, 0.45f), new Color(0.55f, 0.8f, 0.65f), new Color(0.6f, 0.7f, 0.95f), new Color(0.9f, 0.6f, 0.85f) };
        Material glass = Unlit("Street_ShopGlass", new Color(0.7f, 0.88f, 1f));
        for (int i = 0; i < 9; i++)
        {
            float x = -24f + i * 6f;
            float h = 6f + (i * 37 % 5) * 1.5f;
            Material wall = Mat("Street_Shop" + (i % shopColors.Length), shopColors[i % shopColors.Length], 0.15f);
            Box(r, "Shop", new Vector3(x, h / 2f, 17f), new Vector3(5.8f, h, 4f), wall);
            Box(r, "ShopWindow", new Vector3(x, 1.6f, 14.97f), new Vector3(4f, 2f, 0.05f), glass);
            Box(r, "Awning", new Vector3(x, 2.95f, 14.6f), new Vector3(4.6f, 0.15f, 0.9f), Mat("Street_Awning" + (i % 2), i % 2 == 0 ? new Color(0.9f, 0.2f, 0.2f) : new Color(0.15f, 0.55f, 0.35f), 0.2f), 0f, -12f);
            for (int f = 1; f < h / 2.4f - 1; f++)
                Box(r, "UpperWindow", new Vector3(x, 1.2f + f * 2.4f + 1f, 14.97f), new Vector3(3.6f, 1.2f, 0.05f), glass);
        }
        Skyline(r, 36f, 50f, 16, 11);
        Material lamp = Mat("Street_Lamp", new Color(0.22f, 0.25f, 0.3f), 0.5f);
        Material bulb = Unlit("Street_Bulb", new Color(1f, 0.95f, 0.75f));
        foreach (float x in new[] { -12f, -6f, 6f, 12f })
        {
            Cyl(r, "LampPost", new Vector3(x, 2.2f, 11.5f), new Vector3(0.14f, 2.2f, 0.14f), lamp);
            Ball(r, "LampBulb", new Vector3(x, 4.5f, 11.5f), Vector3.one * 0.45f, bulb);
        }
        Cone(r, new Vector3(-4.5f, 0f, 5f), 0.8f);
        Cone(r, new Vector3(-5.2f, 0f, 5.8f), 0.8f);
        Cone(r, new Vector3(4.8f, 0f, 5.4f), 0.8f);
        Tree(r, new Vector3(-9f, 0f, 12f), 1.2f);
        Tree(r, new Vector3(9f, 0f, 12f), 1.1f);
    }

    static void Snow(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.62f, 0.74f, 0.9f);
        th.ambientSky = new Color(0.85f, 0.9f, 1f);
        th.sun = new Color(0.95f, 0.97f, 1f);
        th.fogStart = 25f; th.fogEnd = 80f;
        Floor(r, "Snow", NoiseTexture("Floor_Snow", new Color(0.93f, 0.96f, 1f), new Color(0.82f, 0.88f, 0.97f)), 3f, 0.4f);
        Mountains(r, new Color(0.62f, 0.68f, 0.8f), true, 40f);
        for (int i = 0; i < 14; i++)
        {
            float x = (i % 2 == 0 ? -1f : 1f) * (6f + (i * 3 % 9));
            Pine(r, new Vector3(x, 0f, 8f + (i * 5 % 14)), 1f + (i % 3) * 0.3f, true);
        }
        // Tent and campfire on the left.
        Material tent = Mat("Snow_Tent", new Color(1f, 0.5f, 0.12f), 0.2f);
        Box(r, "Tent", new Vector3(-6.5f, 0f, 6f), new Vector3(2.4f, 2.4f, 2.8f), tent, 0f, 0f, 45f);
        Material log = Mat("Snow_Log", new Color(0.45f, 0.28f, 0.15f), 0.1f);
        Cyl(r, "Log", new Vector3(-3.8f, 0.1f, 5.2f), new Vector3(0.18f, 0.5f, 0.18f), log, 90f, 30f);
        Cyl(r, "Log", new Vector3(-3.8f, 0.1f, 5.2f), new Vector3(0.18f, 0.5f, 0.18f), log, 90f, -30f);
        Ball(r, "Fire", new Vector3(-3.8f, 0.35f, 5.2f), new Vector3(0.45f, 0.6f, 0.45f), Unlit("Snow_Fire", new Color(1f, 0.55f, 0.1f)));
    }

    static void Sea(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.5f, 0.8f, 1f);
        th.fogStart = 40f; th.fogEnd = 140f;
        Floor(r, "Water", WaterTexture(), 4f, 0.85f);
        Material sand = Mat("Sea_Sand", new Color(0.98f, 0.86f, 0.58f), 0.1f);
        Ball(r, "Island", new Vector3(14f, -0.6f, 40f), new Vector3(16f, 3f, 9f), sand);
        Palm(r, new Vector3(12f, 0.6f, 40f), 1.4f);
        Palm(r, new Vector3(16f, 0.5f, 41f), 1.1f);
        Ball(r, "Island2", new Vector3(-22f, -0.8f, 52f), new Vector3(14f, 3f, 8f), sand);
        Palm(r, new Vector3(-22f, 0.4f, 52f), 1.2f);
        Material cloud = Mat("Sky_Cloud", Color.white, 0.1f);
        Cloud(r, new Vector3(-10f, 11f, 50f), cloud, 1.3f);
        Cloud(r, new Vector3(8f, 13f, 60f), cloud, 1.5f);
    }

    static void Mountain(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.55f, 0.8f, 1f);
        th.fogStart = 35f; th.fogEnd = 130f;
        Floor(r, "Grass", NoiseTexture("Floor_Grass", new Color(0.45f, 0.75f, 0.32f), new Color(0.36f, 0.64f, 0.26f)), 3f, 0.1f);
        Material road = Mat("Road_Asphalt", new Color(0.33f, 0.34f, 0.37f), 0.2f);
        Box(r, "Road", new Vector3(0f, 0.01f, 40f), new Vector3(9f, 0.02f, 90f), road);
        Material line = Unlit("Road_Line", new Color(1f, 0.95f, 0.8f));
        for (float z = 4f; z < 84f; z += 5f) Box(r, "RoadDash", new Vector3(0f, 0.025f, z), new Vector3(0.25f, 0.02f, 2.4f), line);
        Material rail = Mat("Road_Rail", new Color(0.8f, 0.82f, 0.86f), 0.6f);
        foreach (float x in new[] { -5f, 5f }) Box(r, "GuardRail", new Vector3(x, 0.6f, 40f), new Vector3(0.12f, 0.35f, 90f), rail);
        Mountains(r, new Color(0.5f, 0.56f, 0.66f), true, 70f);
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Pine(r, new Vector3(side * (7f + (i * 7 % 10)), 0f, 6f + i * 3.2f), 1.1f + (i % 3) * 0.35f, false);
        }
    }

    static void Desert(Transform r, LevelThemeController.Theme th)
    {
        th.sky = new Color(0.72f, 0.86f, 0.98f);
        th.sun = new Color(1f, 0.92f, 0.78f);
        th.sunIntensity = 1.45f;
        th.ambientEquator = new Color(0.82f, 0.72f, 0.6f);
        th.fogStart = 35f; th.fogEnd = 120f;
        Floor(r, "Sand", NoiseTexture("Floor_Sand", new Color(0.96f, 0.8f, 0.55f), new Color(0.9f, 0.72f, 0.46f)), 3f, 0.1f);
        Material mesa = Mat("Desert_Mesa", new Color(0.78f, 0.45f, 0.3f), 0.1f);
        Material mesaTop = Mat("Desert_MesaTop", new Color(0.88f, 0.56f, 0.36f), 0.1f);
        Vector3[] mesas = { new Vector3(-26f, 0f, 55f), new Vector3(-8f, 0f, 70f), new Vector3(18f, 0f, 58f), new Vector3(34f, 0f, 75f) };
        foreach (Vector3 m in mesas)
        {
            float h = 8f + Mathf.Abs(m.x) * 0.15f;
            Box(r, "Mesa", m + new Vector3(0f, h / 2f, 0f), new Vector3(14f, h, 8f), mesa);
            Box(r, "MesaTop", m + new Vector3(0f, h + 0.4f, 0f), new Vector3(15f, 0.8f, 9f), mesaTop);
        }
        string[] cacti = { "cactus_medium_A", "cactus_medium_B", "cactus_small_A", "cactus_small_B" };
        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Prop(r, KayKitFolder, cacti[i % cacti.Length], new Vector3(side * (5f + (i * 5 % 9)), 0f, 6f + i * 2.5f), i * 37f, i % 4 < 2 ? 2.2f : 1.1f);
        }
        Material rock = Mat("Desert_Rock", new Color(0.7f, 0.55f, 0.42f), 0.1f);
        Ball(r, "Rock", new Vector3(-6f, 0.2f, 7f), new Vector3(1.6f, 0.9f, 1.2f), rock);
        Ball(r, "Rock", new Vector3(6.5f, 0.2f, 8f), new Vector3(1.2f, 0.7f, 1f), rock);
        Material wood = Mat("Desert_Wood", new Color(0.55f, 0.38f, 0.22f), 0.1f);
        for (float x = -12f; x <= 12f; x += 3f) Box(r, "FencePost", new Vector3(x, 0.7f, 12f), new Vector3(0.18f, 1.4f, 0.18f), wood);
        Box(r, "FenceWire", new Vector3(0f, 1f, 12f), new Vector3(24f, 0.03f, 0.03f), Mat("Desert_Wire", new Color(0.4f, 0.4f, 0.42f), 0.6f));
        Box(r, "FenceWire", new Vector3(0f, 0.55f, 12f), new Vector3(24f, 0.03f, 0.03f), Mat("Desert_Wire", new Color(0.4f, 0.4f, 0.42f), 0.6f));
    }

    // ---------- indoor ----------
    static Transform Room(Transform r, float wallZ, Material wall, Material floorMat, float width = 44f, float height = 12f)
    {
        Transform room = new GameObject("Room").transform;
        room.SetParent(r, false);
        Box(room, "BackWall", new Vector3(0f, height / 2f, wallZ + 0.3f), new Vector3(width, height, 0.6f), wall);
        Box(room, "LeftWall", new Vector3(-width / 2f, height / 2f, wallZ - 8f), new Vector3(0.6f, height, 18f), wall);
        Box(room, "RightWall", new Vector3(width / 2f, height / 2f, wallZ - 8f), new Vector3(0.6f, height, 18f), wall);
        if (floorMat != null) Box(room, "RoomFloor", new Vector3(0f, -0.005f, wallZ - 20f), new Vector3(width, 0.01f, 60f), floorMat);
        return room;
    }

    static void Restroom(Transform r, LevelThemeController.Theme th, float wallZ)
    {
        th.sky = new Color(0.9f, 0.94f, 0.98f);
        th.ambientSky = new Color(0.95f, 0.97f, 1f);
        Material walls = TexMat("Restroom_WallTiles", TileTexture("Wall_WhiteTiles", new Color(0.96f, 0.97f, 0.99f), new Color(0.78f, 0.84f, 0.9f), 64, 3), new Vector2(22f, 6f), 0.6f);
        Material floor = TexMat("Restroom_FloorTiles", TileTexture("Floor_SmallTiles", new Color(0.55f, 0.66f, 0.8f), new Color(0.88f, 0.92f, 0.97f), 64, 3), new Vector2(60f, 80f), 0.5f);
        Room(r, wallZ, walls, floor);
        Material stall = Mat("Restroom_Stall", new Color(0.3f, 0.55f, 0.85f), 0.4f);
        for (int i = 0; i < 3; i++)
        {
            float x = -9f + i * 2.4f;
            Box(r, "StallDoor", new Vector3(x, 1.25f, wallZ - 2.2f), new Vector3(2f, 2.3f, 0.08f), stall);
            Box(r, "StallWall", new Vector3(x - 1.15f, 1.25f, wallZ - 1.1f), new Vector3(0.08f, 2.3f, 2.2f), stall);
        }
        Material porcelain = Mat("Restroom_Porcelain", Color.white, 0.75f);
        Material mirror = Mat("Restroom_Mirror", new Color(0.75f, 0.88f, 0.98f), 0.95f);
        for (int i = 0; i < 3; i++)
        {
            float x = 4f + i * 2.2f;
            Box(r, "Sink", new Vector3(x, 0.9f, wallZ - 0.4f), new Vector3(1.4f, 0.25f, 0.8f), porcelain);
            Box(r, "Mirror", new Vector3(x, 2.4f, wallZ - 0.02f), new Vector3(1.3f, 1.6f, 0.04f), mirror);
        }
        Box(r, "Counter", new Vector3(6.2f, 0.45f, wallZ - 0.4f), new Vector3(7f, 0.9f, 0.85f), Mat("Restroom_Counter", new Color(0.25f, 0.28f, 0.33f), 0.5f));
        Prop(r, KenneyFolder, "pottedPlant", new Vector3(10.5f, 0f, wallZ - 1f), 0f, 1.6f);
        CeilingLights(r, wallZ);
    }

    static void Gym(Transform r, LevelThemeController.Theme th, float wallZ)
    {
        th.sky = new Color(0.7f, 0.82f, 0.95f);
        Material wall = Mat("Gym_Wall", new Color(0.24f, 0.3f, 0.42f), 0.2f);
        Material floor = TexMat("Gym_Floor", TileTexture("Floor_Rubber", new Color(0.22f, 0.24f, 0.28f), new Color(0.3f, 0.32f, 0.37f), 64, 2), new Vector2(40f, 60f), 0.2f);
        Room(r, wallZ, wall, floor);
        Material glass = Unlit("Gym_Window", new Color(0.65f, 0.85f, 1f));
        for (int i = 0; i < 4; i++) Box(r, "BigWindow", new Vector3(-12f + i * 8f, 4.5f, wallZ - 0.02f), new Vector3(6.5f, 4f, 0.04f), glass);
        Box(r, "Stripe", new Vector3(0f, 1.4f, wallZ - 0.03f), new Vector3(44f, 0.35f, 0.04f), Mat("Gym_Stripe", new Color(1f, 0.75f, 0.1f), 0.3f));
        Material iron = Mat("Gym_Iron", new Color(0.12f, 0.12f, 0.14f), 0.6f);
        Material plate = Mat("Gym_Plate", new Color(0.85f, 0.15f, 0.15f), 0.4f);
        Box(r, "Rack", new Vector3(-7f, 0.8f, wallZ - 1f), new Vector3(3.5f, 0.15f, 0.6f), iron);
        Box(r, "RackLow", new Vector3(-7f, 0.35f, wallZ - 1f), new Vector3(3.5f, 0.15f, 0.6f), iron);
        for (int i = 0; i < 6; i++)
        {
            Vector3 c = new Vector3(-8.5f + i * 0.6f, 0.98f, wallZ - 1f);
            Cyl(r, "Dumbbell", c, new Vector3(0.08f, 0.25f, 0.08f), iron, 90f);
            Cyl(r, "DumbbellEnd", c + new Vector3(0f, 0f, 0.22f), new Vector3(0.22f, 0.05f, 0.22f), plate, 90f);
            Cyl(r, "DumbbellEnd", c + new Vector3(0f, 0f, -0.22f), new Vector3(0.22f, 0.05f, 0.22f), plate, 90f);
        }
        Material bag = Mat("Gym_Bag", new Color(0.85f, 0.12f, 0.12f), 0.35f);
        Box(r, "BagChain", new Vector3(7f, 3.6f, wallZ - 2f), new Vector3(0.05f, 1.4f, 0.05f), iron);
        Capsule(r, "PunchingBag", new Vector3(7f, 2.1f, wallZ - 2f), new Vector3(0.9f, 1f, 0.9f), bag);
        Ball(r, "ExerciseBall", new Vector3(9.5f, 0.45f, wallZ - 1.5f), Vector3.one * 0.9f, Mat("Gym_Ball", new Color(0.2f, 0.45f, 0.9f), 0.5f));
        Box(r, "Bench", new Vector3(-4f, 0.45f, wallZ - 2.5f), new Vector3(0.5f, 0.12f, 1.6f), Mat("Gym_Bench", new Color(0.15f, 0.15f, 0.18f), 0.3f));
        CeilingLights(r, wallZ);
    }

    static void Home(Transform r, LevelThemeController.Theme th, float wallZ)
    {
        th.sky = new Color(0.95f, 0.88f, 0.78f);
        th.sun = new Color(1f, 0.92f, 0.8f);
        th.ambientEquator = new Color(0.78f, 0.7f, 0.62f);
        Material wall = Mat("Home_Wall", new Color(0.96f, 0.88f, 0.76f), 0.15f);
        Material floor = TexMat("Home_Wood", WoodTexture(), new Vector2(20f, 40f), 0.35f);
        Room(r, wallZ, wall, floor);
        Box(r, "Wainscot", new Vector3(0f, 0.5f, wallZ - 0.02f), new Vector3(44f, 1f, 0.04f), Mat("Home_Wainscot", new Color(0.62f, 0.42f, 0.3f), 0.3f));
        Material glass = Unlit("Home_Window", new Color(0.7f, 0.87f, 1f));
        Material curtain = Mat("Home_Curtain", new Color(0.3f, 0.42f, 0.75f), 0.1f);
        foreach (float x in new[] { -6f, 6f })
        {
            Box(r, "Window", new Vector3(x, 3.4f, wallZ - 0.02f), new Vector3(2.8f, 2.4f, 0.04f), glass);
            Box(r, "CurtainL", new Vector3(x - 1.7f, 3.3f, wallZ - 0.1f), new Vector3(0.7f, 3f, 0.1f), curtain);
            Box(r, "CurtainR", new Vector3(x + 1.7f, 3.3f, wallZ - 0.1f), new Vector3(0.7f, 3f, 0.1f), curtain);
        }
        Prop(r, KayKitFolder, "couch_pillows", new Vector3(-7.5f, 0f, wallZ - 1.2f), 180f, 1.3f);
        Prop(r, KayKitFolder, "lamp_standing", new Vector3(-10f, 0f, wallZ - 1f), 0f, 2.6f);
        Prop(r, KayKitFolder, "shelf_B_large_decorated", new Vector3(8f, 0f, wallZ - 0.6f), 180f, 2.6f);
        Prop(r, KayKitFolder, "armchair_pillows", new Vector3(10.5f, 0f, wallZ - 1.5f), 200f, 1.3f);
        Prop(r, KayKitFolder, "rug_rectangle_stripes_A", new Vector3(-6f, 0.01f, wallZ - 2.6f), 0f, 0.05f, 4f);
        Prop(r, KayKitFolder, "pictureframe_large_A", new Vector3(0f, 3.6f, wallZ - 0.05f), 180f, 1.4f);
        Prop(r, KayKitFolder, "table_low", new Vector3(-5f, 0f, wallZ - 3f), 0f, 0.6f);
    }

    static void Palace(Transform r, LevelThemeController.Theme th, float wallZ)
    {
        th.sky = new Color(0.98f, 0.9f, 0.8f);
        th.sun = new Color(1f, 0.9f, 0.75f);
        Material wall = Mat("Palace_Wall", new Color(0.95f, 0.86f, 0.7f), 0.3f);
        Material floor = TexMat("Palace_Marble", CheckerTexture("Floor_Marble", new Color(0.97f, 0.95f, 0.9f), new Color(0.78f, 0.7f, 0.6f)), new Vector2(30f, 40f), 0.8f);
        Room(r, wallZ, wall, floor, 44f, 14f);
        Material carpet = Mat("Palace_Carpet", new Color(0.75f, 0.08f, 0.12f), 0.15f);
        Box(r, "RedCarpet", new Vector3(0f, 0.012f, wallZ - 8f), new Vector3(4f, 0.02f, 18f), carpet);
        Material gold = Mat("Palace_Gold", new Color(1f, 0.78f, 0.25f), 0.8f, null, 0.8f);
        Material column = Mat("Palace_Column", new Color(0.98f, 0.96f, 0.92f), 0.6f);
        foreach (float x in new[] { -12f, -6f, 6f, 12f })
        {
            Cyl(r, "Column", new Vector3(x, 4f, wallZ - 1.2f), new Vector3(1f, 4f, 1f), column);
            Box(r, "ColumnCap", new Vector3(x, 8.1f, wallZ - 1.2f), new Vector3(1.4f, 0.3f, 1.4f), gold);
            Box(r, "ColumnBase", new Vector3(x, 0.15f, wallZ - 1.2f), new Vector3(1.4f, 0.3f, 1.4f), gold);
        }
        Material banner = Mat("Palace_Banner", new Color(0.65f, 0.08f, 0.15f), 0.2f);
        foreach (float x in new[] { -9f, 9f })
        {
            Box(r, "Banner", new Vector3(x, 5f, wallZ - 0.05f), new Vector3(1.8f, 4.2f, 0.05f), banner);
            Box(r, "BannerCrest", new Vector3(x, 5.6f, wallZ - 0.09f), new Vector3(0.8f, 0.8f, 0.04f), gold);
        }
        Ball(r, "Chandelier", new Vector3(0f, 9f, wallZ - 5f), new Vector3(1.6f, 0.8f, 1.6f), gold);
        Prop(r, KenneyFolder, "pottedPlant", new Vector3(-3.5f, 0f, wallZ - 1f), 0f, 1.8f);
        Prop(r, KenneyFolder, "pottedPlant", new Vector3(3.5f, 0f, wallZ - 1f), 0f, 1.8f);
    }

    static void Station(Transform r, LevelThemeController.Theme th, float wallZ)
    {
        th.sky = new Color(0.62f, 0.8f, 0.98f);
        Material wall = TexMat("Station_Brick", BrickTexture(), new Vector2(14f, 4f), 0.1f);
        Material floor = TexMat("Station_Platform", TileTexture("Floor_Platform", new Color(0.7f, 0.72f, 0.76f), new Color(0.6f, 0.62f, 0.66f), 128, 3), new Vector2(40f, 60f), 0.3f);
        Transform room = Room(r, wallZ + 2f, wall, floor, 44f, 6f);
        Object.DestroyImmediate(room.Find("LeftWall").gameObject);
        Object.DestroyImmediate(room.Find("RightWall").gameObject);
        Box(r, "EdgeLine", new Vector3(-3f, 0.01f, 0f), new Vector3(0.3f, 0.02f, 30f), Unlit("Station_Yellow", new Color(1f, 0.82f, 0.1f)));
        Material steel = Mat("Station_Steel", new Color(0.35f, 0.4f, 0.48f), 0.6f);
        foreach (float x in new[] { -10f, 0f, 10f })
            Box(r, "Pillar", new Vector3(x, 3.5f, wallZ), new Vector3(0.5f, 7f, 0.5f), steel);
        Box(r, "Roof", new Vector3(0f, 7.1f, wallZ - 4f), new Vector3(44f, 0.3f, 12f), steel);
        Material sign = Mat("Station_Sign", new Color(0.15f, 0.3f, 0.65f), 0.4f);
        Box(r, "PlatformSign", new Vector3(-5f, 4.6f, wallZ + 1.6f), new Vector3(3.2f, 1f, 0.1f), sign);
        Box(r, "PlatformSignStripe", new Vector3(-5f, 4.6f, wallZ + 1.54f), new Vector3(2.6f, 0.18f, 0.02f), Unlit("Station_White", Color.white));
        Material bench = Mat("Station_Bench", new Color(0.55f, 0.36f, 0.2f), 0.3f);
        foreach (float x in new[] { 6f, 9f })
        {
            Box(r, "Bench", new Vector3(x, 0.5f, wallZ + 1f), new Vector3(2.4f, 0.12f, 0.6f), bench);
            Box(r, "BenchBack", new Vector3(x, 0.9f, wallZ + 1.3f), new Vector3(2.4f, 0.6f, 0.1f), bench);
        }
        Cyl(r, "Clock", new Vector3(3f, 4.8f, wallZ + 1.6f), new Vector3(1f, 0.05f, 1f), Mat("Station_Clock", Color.white, 0.5f), 90f);
        Skyline(r, 34f, 46f, 14, 3);
    }

    static void Stage(Transform r, LevelThemeController.Theme th, float wallZ)
    {
        th.sky = new Color(0.16f, 0.08f, 0.3f);
        th.ambientSky = new Color(0.55f, 0.4f, 0.85f);
        th.ambientEquator = new Color(0.4f, 0.28f, 0.6f);
        th.ambientGround = new Color(0.2f, 0.12f, 0.3f);
        th.sun = new Color(0.95f, 0.8f, 1f);
        th.sunIntensity = 1.05f;
        th.fogStart = 20f; th.fogEnd = 70f;
        Material back = TexMat("Stage_LED", DotTexture(), new Vector2(10f, 3f), 0.3f, true);
        Material floor = TexMat("Stage_Floor", WoodTexture("Floor_StageWood", new Color(0.55f, 0.32f, 0.2f), new Color(0.42f, 0.24f, 0.15f)), new Vector2(20f, 40f), 0.75f);
        Room(r, wallZ, back, floor, 44f, 14f);
        Material truss = Mat("Stage_Truss", new Color(0.7f, 0.72f, 0.78f), 0.8f);
        foreach (float x in new[] { -9f, 9f }) Box(r, "TrussPost", new Vector3(x, 4.5f, wallZ - 1.5f), new Vector3(0.4f, 9f, 0.4f), truss);
        Box(r, "TrussTop", new Vector3(0f, 9f, wallZ - 1.5f), new Vector3(18.4f, 0.4f, 0.4f), truss);
        Color[] colors = { new Color(1f, 0.3f, 0.85f), new Color(0.3f, 0.6f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.4f, 1f, 0.6f) };
        for (int i = 0; i < 4; i++)
        {
            float x = -6f + i * 4f;
            Box(r, "SpotHousing", new Vector3(x, 8.6f, wallZ - 1.5f), new Vector3(0.5f, 0.5f, 0.6f), Mat("Stage_Black", new Color(0.08f, 0.08f, 0.1f), 0.5f));
            Material beam = Unlit("Stage_Beam" + i, new Color(colors[i].r, colors[i].g, colors[i].b), 0.22f);
            Cyl(r, "SpotBeam", new Vector3(x + (i < 2 ? 1.2f : -1.2f), 4.4f, wallZ - 2.5f), new Vector3(1.4f, 4.2f, 1.4f), beam, 0f, 0f, i < 2 ? -15f : 15f);
        }
        Material speaker = Mat("Stage_Speaker", new Color(0.08f, 0.08f, 0.1f), 0.4f);
        Material cone = Mat("Stage_SpeakerCone", new Color(0.25f, 0.25f, 0.3f), 0.6f);
        foreach (float x in new[] { -11.5f, 11.5f })
        {
            Box(r, "Speaker", new Vector3(x, 1.5f, wallZ - 1.5f), new Vector3(2f, 3f, 1.4f), speaker);
            Cyl(r, "Woofer", new Vector3(x, 1.0f, wallZ - 2.22f), new Vector3(1.3f, 0.03f, 1.3f), cone, 90f);
            Cyl(r, "Tweeter", new Vector3(x, 2.3f, wallZ - 2.22f), new Vector3(0.7f, 0.03f, 0.7f), cone, 90f);
        }
        Material bulb = Unlit("Stage_Bulb", new Color(1f, 0.92f, 0.6f));
        for (float x = -10f; x <= 10f; x += 1.25f) Ball(r, "EdgeBulb", new Vector3(x, 0.12f, wallZ - 6f), Vector3.one * 0.2f, bulb);
    }

    // ---------- shared pieces ----------
    static void CeilingLights(Transform r, float wallZ)
    {
        Material light = Unlit("Ceiling_Light", new Color(1f, 0.98f, 0.92f));
        foreach (float x in new[] { -8f, 0f, 8f }) Box(r, "CeilingLight", new Vector3(x, 7.8f, wallZ - 4f), new Vector3(2.6f, 0.1f, 0.6f), light);
    }

    static void Skyline(Transform r, float zNear, float zFar, int count, int seed)
    {
        Color[] tones = { new Color(0.62f, 0.72f, 0.88f), new Color(0.7f, 0.78f, 0.92f), new Color(0.55f, 0.64f, 0.8f), new Color(0.78f, 0.84f, 0.95f) };
        Texture2D windows = WindowTexture();
        for (int i = 0; i < count; i++)
        {
            int k = (i * 17 + seed * 31) % 97;
            float x = -50f + i * (100f / count) + (k % 5) - 2f;
            float z = Mathf.Lerp(zNear, zFar, (k % 7) / 6f);
            float h = 8f + (k % 9) * 2.6f;
            float w = 5f + (k % 4) * 1.5f;
            Material m = TexMat("City_Building" + (i % tones.Length), windows, new Vector2(2f, 4f), 0.3f, false, tones[i % tones.Length]);
            Box(r, "Building", new Vector3(x, h / 2f, z), new Vector3(w, h, w), m);
        }
    }

    static void Mountains(Transform r, Color rockColor, bool snowCaps, float z)
    {
        Material rock = Mat("Mountain_Rock_" + ColorKey(rockColor), rockColor, 0.1f);
        Material snow = Mat("Mountain_Snow", new Color(0.97f, 0.98f, 1f), 0.3f);
        float[] xs = { -55f, -30f, -8f, 16f, 40f, 62f };
        for (int i = 0; i < xs.Length; i++)
        {
            float h = 22f + (i * 13 % 4) * 7f;
            float radius = 16f + (i * 7 % 3) * 5f;
            Vector3 p = new Vector3(xs[i], 0f, z + (i % 2) * 12f);
            ConeMesh(r, "Mountain", p, radius, h, rock);
            if (snowCaps) ConeMesh(r, "SnowCap", p + new Vector3(0f, h * 0.62f, 0f), radius * 0.4f, h * 0.4f, snow);
        }
    }

    static void Pine(Transform r, Vector3 p, float s, bool snowy)
    {
        Material trunk = Mat("Tree_Trunk", new Color(0.45f, 0.3f, 0.18f), 0.1f);
        Material leaves = Mat(snowy ? "Tree_PineSnow" : "Tree_Pine", snowy ? new Color(0.2f, 0.42f, 0.32f) : new Color(0.16f, 0.5f, 0.28f), 0.15f);
        Cyl(r, "Trunk", p + new Vector3(0f, 0.5f * s, 0f), new Vector3(0.3f, 0.5f, 0.3f) * s, trunk);
        for (int i = 0; i < 3; i++)
            ConeMesh(r, "PineLayer", p + new Vector3(0f, (0.8f + i * 0.9f) * s, 0f), (1.4f - i * 0.35f) * s, 1.6f * s, leaves);
        if (snowy) ConeMesh(r, "PineSnow", p + new Vector3(0f, 2.9f * s, 0f), 0.45f * s, 0.6f * s, Mat("Mountain_Snow", new Color(0.97f, 0.98f, 1f), 0.3f));
    }

    static void Tree(Transform r, Vector3 p, float s)
    {
        Cyl(r, "Trunk", p + new Vector3(0f, 0.9f * s, 0f), new Vector3(0.3f, 0.9f, 0.3f) * s, Mat("Tree_Trunk", new Color(0.45f, 0.3f, 0.18f), 0.1f));
        Ball(r, "Crown", p + new Vector3(0f, 2.6f * s, 0f), new Vector3(2.2f, 2f, 2.2f) * s, Mat("Tree_Leaves", new Color(0.3f, 0.65f, 0.3f), 0.15f));
    }

    static void Palm(Transform r, Vector3 p, float s)
    {
        Material trunk = Mat("Palm_Trunk", new Color(0.62f, 0.45f, 0.28f), 0.1f);
        Material leaf = Mat("Palm_Leaf", new Color(0.25f, 0.65f, 0.3f), 0.2f);
        Cyl(r, "PalmTrunk", p + new Vector3(0.3f * s, 2f * s, 0f), new Vector3(0.35f, 2f, 0.35f) * s, trunk, 0f, 0f, -8f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f;
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            Box(r, "PalmLeaf", p + new Vector3(0.6f * s, 4f * s, 0f) + dir * 1.1f * s, new Vector3(0.6f, 0.08f, 2.4f) * s, leaf, a, 20f);
        }
    }

    static void Cloud(Transform r, Vector3 p, Material m, float s)
    {
        Ball(r, "Cloud", p, new Vector3(4f, 2f, 2f) * s, m);
        Ball(r, "Cloud", p + new Vector3(-1.8f, -0.3f, 0.2f) * s, new Vector3(2.8f, 1.6f, 1.8f) * s, m);
        Ball(r, "Cloud", p + new Vector3(1.9f, -0.4f, -0.1f) * s, new Vector3(2.6f, 1.4f, 1.8f) * s, m);
    }

    static void Barrier(Transform r, Vector3 p, float yaw)
    {
        Material stripes = TexMat("Barrier_Stripes", StripeTexture(), new Vector2(2f, 1f), 0.3f);
        Material leg = Mat("Barrier_Leg", new Color(0.3f, 0.3f, 0.32f), 0.3f);
        Box(r, "BarrierBoard", p + new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 0.35f, 0.08f), stripes, yaw);
        Box(r, "BarrierLeg", p + new Vector3(-0.75f, 0.4f, 0f), new Vector3(0.08f, 0.8f, 0.4f), leg, yaw);
        Box(r, "BarrierLeg", p + new Vector3(0.75f, 0.4f, 0f), new Vector3(0.08f, 0.8f, 0.4f), leg, yaw);
    }

    static void Cone(Transform r, Vector3 p, float h)
    {
        ConeMesh(r, "TrafficCone", p, 0.28f * h / 0.8f, h, Mat("Traffic_Orange", new Color(1f, 0.45f, 0.1f), 0.4f));
        Cyl(r, "ConeBand", p + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.3f, 0.04f, 0.3f) * (h / 0.8f), Mat("Traffic_White", Color.white, 0.4f));
        Box(r, "ConeBase", p + new Vector3(0f, 0.02f, 0f), new Vector3(0.6f, 0.04f, 0.6f) * (h / 0.8f), Mat("Traffic_Orange", new Color(1f, 0.45f, 0.1f), 0.4f));
    }

    static void Floor(Transform r, string name, Texture2D texture, float tileMeters, float smoothness, float tileOverride = 0f)
    {
        const float size = 260f;
        float tiles = size / (tileOverride > 0f ? tileOverride : tileMeters);
        Material m = TexMat("Floor_" + name, texture, new Vector2(tiles, tiles), smoothness);
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Floor_" + name;
        plane.transform.SetParent(r, false);
        plane.transform.localPosition = new Vector3(0f, -0.01f, 60f);
        plane.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
        Renderer renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = m;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    // =====================================================================================================
    // Primitives
    // =====================================================================================================
    static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material m, float yaw, float pitch, float roll)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        go.isStatic = true;
        return go;
    }

    static GameObject Box(Transform p, string n, Vector3 pos, Vector3 size, Material m, float yaw = 0f, float pitch = 0f, float roll = 0f)
        => Prim(PrimitiveType.Cube, p, n, pos, size, m, yaw, pitch, roll);

    // Cylinder primitive: scale.y is the half height, as in Unity.
    static GameObject Cyl(Transform p, string n, Vector3 pos, Vector3 scale, Material m, float pitch = 0f, float yaw = 0f, float roll = 0f)
        => Prim(PrimitiveType.Cylinder, p, n, pos, scale, m, yaw, pitch, roll);

    static GameObject Ball(Transform p, string n, Vector3 pos, Vector3 scale, Material m)
        => Prim(PrimitiveType.Sphere, p, n, pos, scale, m, 0f, 0f, 0f);

    static GameObject Capsule(Transform p, string n, Vector3 pos, Vector3 scale, Material m)
        => Prim(PrimitiveType.Capsule, p, n, pos, scale, m, 0f, 0f, 0f);

    static Mesh coneMesh;

    static GameObject ConeMesh(Transform parent, string name, Vector3 basePos, float radius, float height, Material m)
    {
        if (coneMesh == null)
        {
            string path = ThemeFolder + "/Cone.asset";
            EnsureFolder(ThemeFolder);
            coneMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (coneMesh == null)
            {
                coneMesh = BuildCone(24);
                AssetDatabase.CreateAsset(coneMesh, path);
            }
        }
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = basePos;
        go.transform.localScale = new Vector3(radius, height, radius);
        go.GetComponent<MeshFilter>().sharedMesh = coneMesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
        return go;
    }

    // Unit cone: base radius 1 at y = 0, tip at y = 1, flat-ish shading per side plus a base cap.
    static Mesh BuildCone(int sides)
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector3> n = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 tip = Vector3.up;
            Vector3 n0 = new Vector3(p0.x, 0.6f, p0.z).normalized, n1 = new Vector3(p1.x, 0.6f, p1.z).normalized;
            int b = v.Count;
            v.Add(p0); v.Add(tip); v.Add(p1);
            n.Add(n0); n.Add((n0 + n1).normalized); n.Add(n1);
            t.AddRange(new[] { b, b + 1, b + 2 });
            int c = v.Count;
            v.Add(Vector3.zero); v.Add(p1); v.Add(p0);
            n.Add(Vector3.down); n.Add(Vector3.down); n.Add(Vector3.down);
            t.AddRange(new[] { c, c + 1, c + 2 });
        }
        Mesh mesh = new Mesh { name = "ThemeCone" };
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // CC0 prop (Kenney Furniture Kit or KayKit Furniture Bits) scaled to a height (or a width for flat items).
    static Transform Prop(Transform parent, string folder, string name, Vector3 position, float yaw, float height, float width = 0f)
    {
        string path = folder + "/" + name + ".fbx";
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null) { report.AppendLine("  missing prop " + path); return null; }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.transform.SetParent(parent, false);
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds b = Bounds(instance);
        float scale = width > 0f ? width / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z)) : height / Mathf.Max(0.01f, b.size.y);
        instance.transform.localScale = Vector3.one * scale;
        instance.transform.position = position;
        b = Bounds(instance);
        instance.transform.position += new Vector3(position.x - b.center.x, position.y - b.min.y, position.z - b.center.z);
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = renderer.sharedMaterials.Select(LitCopy).ToArray();
        instance.isStatic = true;
        return instance.transform;
    }

    static Bounds Bounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static void StripColliders(Transform root)
    {
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
    }

    // =====================================================================================================
    // Materials and generated textures
    // =====================================================================================================
    static Material Mat(string name, Color color, float smoothness, string folder = null, float metallic = 0f)
    {
        folder = folder ?? ThemeMaterialFolder;
        EnsureFolder(folder);
        string path = folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Unlit colour (windows, sky panes, bulbs). alpha < 1 makes a transparent beam.
    static Material Unlit(string name, Color color, float alpha = 1f)
    {
        EnsureFolder(ThemeMaterialFolder);
        string path = ThemeMaterialFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
        if (alpha < 1f)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);   // additive glow for light beams
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material TexMat(string name, Texture2D texture, Vector2 tiling, float smoothness, bool emissive = false, Color? tint = null)
    {
        Material m = Mat(name, tint ?? Color.white, smoothness);
        m.SetTexture("_BaseMap", texture);
        m.SetTextureScale("_BaseMap", tiling);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", texture);
            m.SetTextureScale("_EmissionMap", tiling);
            m.SetColor("_EmissionColor", Color.white * 0.8f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // Kenney / KayKit materials import with the built-in shader (pink under URP): URP copies with the same colour and texture.
    static Material LitCopy(Material source)
    {
        if (source == null) return null;
        if (source.shader != null && source.shader.name.StartsWith("Universal Render Pipeline")) return source;
        Color color = source.HasProperty("_Color") ? source.color : Color.white;
        Material m = Mat("Prop_" + source.name, color, 0.2f);
        if (source.HasProperty("_MainTex") && source.mainTexture != null) m.SetTexture("_BaseMap", source.mainTexture);
        return m;
    }

    static string ColorKey(Color c) => ((int)(c.r * 99)).ToString("00") + ((int)(c.g * 99)).ToString("00") + ((int)(c.b * 99)).ToString("00");

    static Texture2D MakeTexture(string name, int w, int h, Func<int, int, Color> pixel)
    {
        EnsureFolder(ThemeFolder);
        string path = ThemeFolder + "/" + name + ".png";
        Texture2D texture = new Texture2D(w, h, TextureFormat.RGB24, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                texture.SetPixel(x, y, pixel(x, y));
        texture.Apply();
        File.WriteAllBytes(Path.Combine(ProjectRoot, path), texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 4;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Hash(int x, int y) => Mathf.Abs(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f) % 1f;

    static Texture2D TileTexture(string name, Color tile, Color grout, int size, int line)
        => MakeTexture(name, size, size, (x, y) =>
        {
            bool g = x < line || y < line;
            return g ? grout : tile * (0.97f + 0.03f * Hash(x / 8, y / 8));
        });

    static Texture2D CheckerTexture(string name, Color a, Color b)
        => MakeTexture(name, 128, 128, (x, y) => ((x / 64 + y / 64) % 2 == 0 ? a : b) * (0.97f + 0.03f * Hash(x, y)));

    static Texture2D NoiseTexture(string name, Color a, Color b)
        => MakeTexture(name, 128, 128, (x, y) =>
        {
            float n = 0.6f * Hash(x / 16, y / 16) + 0.4f * Hash(x / 4, y / 4);
            return Color.Lerp(a, b, n);
        });

    static Texture2D WoodTexture(string name = "Floor_Wood", Color? light = null, Color? dark = null)
    {
        Color a = light ?? new Color(0.82f, 0.6f, 0.4f), b = dark ?? new Color(0.7f, 0.48f, 0.3f);
        return MakeTexture(name, 128, 128, (x, y) =>
        {
            int plank = x / 32;
            bool seam = x % 32 == 0 || (y + plank * 40) % 128 == 0;
            float grain = 0.5f + 0.5f * Mathf.Sin((y + plank * 17) * 0.35f + Hash(plank, 3) * 6f);
            Color c = Color.Lerp(a, b, 0.25f * grain + 0.35f * Hash(plank, 1));
            return seam ? b * 0.75f : c;
        });
    }

    static Texture2D StreetTexture()
        => MakeTexture("Floor_Asphalt", 128, 128, (x, y) =>
        {
            Color asphalt = new Color(0.32f, 0.33f, 0.36f) * (0.95f + 0.05f * Hash(x / 2, y / 2));
            bool dash = x >= 62 && x <= 65 && y % 64 < 32;
            return dash ? new Color(0.98f, 0.95f, 0.85f) : asphalt;
        });

    static Texture2D WaterTexture()
        => MakeTexture("Floor_Water", 128, 128, (x, y) =>
        {
            float wave = Mathf.Sin(x * 0.2f + Mathf.Sin(y * 0.15f) * 2f);
            Color deep = new Color(0.16f, 0.52f, 0.86f), light = new Color(0.45f, 0.78f, 0.98f);
            return wave > 0.92f ? Color.white * 0.95f : Color.Lerp(deep, light, 0.35f + 0.25f * wave);
        });

    static Texture2D BrickTexture()
        => MakeTexture("Wall_Brick", 128, 64, (x, y) =>
        {
            int row = y / 16;
            int offset = row % 2 == 0 ? 0 : 16;
            bool mortar = y % 16 < 2 || (x + offset) % 32 < 2;
            return mortar ? new Color(0.85f, 0.82f, 0.78f) : new Color(0.68f, 0.3f, 0.24f) * (0.9f + 0.1f * Hash((x + offset) / 32, row));
        });

    static Texture2D WindowTexture()
        => MakeTexture("Building_Windows", 64, 64, (x, y) =>
        {
            bool window = x % 16 >= 4 && x % 16 < 13 && y % 16 >= 5 && y % 16 < 13;
            return window ? new Color(0.88f, 0.95f, 1f) : Color.white * 0.82f;
        });

    static Texture2D DotTexture()
        => MakeTexture("Stage_LEDDots", 64, 64, (x, y) =>
        {
            float dx = x % 8 - 3.5f, dy = y % 8 - 3.5f;
            bool dot = dx * dx + dy * dy < 6f;
            Color c = Color.Lerp(new Color(0.5f, 0.2f, 1f), new Color(0.2f, 0.5f, 1f), (float)x / 64f);
            return dot ? c : new Color(0.07f, 0.04f, 0.14f);
        });

    static Texture2D StripeTexture()
        => MakeTexture("Barrier_Stripes", 64, 32, (x, y) => ((x + y) / 16) % 2 == 0 ? new Color(1f, 0.8f, 0.1f) : new Color(0.12f, 0.12f, 0.14f));

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    // =====================================================================================================
    // Previews
    // =====================================================================================================
    static void RenderPreviews(LevelThemeController controller, PunchController punch)
    {
        Camera cam = punch.cam != null ? punch.cam : Camera.main;
        if (cam == null) { report.AppendLine("Previews skipped: no camera"); return; }
        RenderTexture rt = new RenderTexture(1600, 720, 24);
        RenderTexture previousActive = RenderTexture.active;
        RenderTexture previousTarget = cam.targetTexture;
        Texture2D image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        bool asyncShaders = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;   // otherwise objects whose shaders are still compiling are skipped
        try
        {
            for (int i = 0; i < controller.themes.Length; i++)
            {
                controller.Apply(i);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                string file = "Theme_" + i.ToString("00") + "_" + controller.themes[i].name + ".png";
                File.WriteAllBytes(Path.Combine(ProjectRoot, "Logs", file), image.EncodeToPNG());
            }
            report.AppendLine("Previews: Logs/Theme_XX_<name>.png (" + controller.themes.Length + ")");
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(rt);
        }
    }
}
