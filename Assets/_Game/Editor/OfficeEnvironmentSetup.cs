using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dresses the shared arena of the Prototype scene like the HUD mockups (Design/Mockups/10_HUD_Plain.png):
// light-blue tiled floor, light sky, and office furniture from the Kenney Furniture Kit (CC0) at the sides
// (desk with computer and plant on the left, filing cabinets, bookcase, plants and a coffee corner on the right).
// Everything lives under "Arena_Backdrop" so runner levels (HideSceneObjectsWhileActive) still hide it in one go.
// Props have no colliders, so knocked-out bosses fly through them instead of getting stuck.
// Runs once when ProjectSettings/OfficeEnvironmentSetup.pending exists, or from the menu. Report: Logs/OfficeEnvironmentSetup.txt.
[InitializeOnLoad]
public static class OfficeEnvironmentSetup
{
    const string PendingFileName = "OfficeEnvironmentSetup.pending";
    const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";
    const string PropFolder = "Assets/_Game/Art/Environment/Office";
    const string MaterialFolder = "Assets/_Game/Art/Materials/Office";
    const string FloorTexturePath = "Assets/_Game/Art/Environment/OfficeFloorGrid.png";
    const float DeskHeight = 0.95f;   // world units; the boss is about 2.2 tall

    static readonly StringBuilder report = new StringBuilder();
    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    static OfficeEnvironmentSetup()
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

    [MenuItem("Annoying Boss Punch/11. Build Office Arena (Kenney furniture)")]
    public static void Run()
    {
        report.Clear();
        report.AppendLine("Office arena setup " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            OfficeBossSetup.ApplyFixes(report);   // boss facing and held items, before the scene is dressed
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Build(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("RESULT: OK");
        }
        catch (Exception exception)
        {
            report.AppendLine("RESULT: FAILED " + exception);
            Debug.LogException(exception);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "OfficeEnvironmentSetup.txt"), report.ToString());
        Debug.Log("[OfficeArena] " + report.ToString().Replace("\n", " | "));
    }

    static void Build(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        GameObject Find(string name) => roots.FirstOrDefault(r => r.name == name);

        // Arena_Backdrop becomes a group: the old wall cube is kept as BackWall inside it.
        GameObject backdrop = Find("Arena_Backdrop");
        if (backdrop == null) throw new InvalidOperationException("Arena_Backdrop not found in " + ScenePath);
        Transform group;
        if (backdrop.GetComponent<MeshRenderer>() != null)
        {
            backdrop.name = "BackWall";
            group = new GameObject("Arena_Backdrop").transform;
            SceneManager.MoveGameObjectToScene(group.gameObject, scene);
            backdrop.transform.SetParent(group, true);
        }
        else group = backdrop.transform;
        Transform old = group.Find("OfficeProps");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        Transform props = new GameObject("OfficeProps").transform;
        props.SetParent(group, false);

        // Colours from the mockups.
        Transform wall = group.Find("BackWall");
        if (wall != null) wall.GetComponent<Renderer>().sharedMaterial = FlatMaterial("Mat_OfficeWall", new Color(0.62f, 0.8f, 0.98f));
        GameObject ground = Find("Ground");
        if (ground != null) ground.GetComponent<Renderer>().sharedMaterial = FloorMaterial();
        GameObject stage = Find("Boss_Stage");
        if (stage != null) stage.GetComponent<Renderer>().sharedMaterial = FlatMaterial("Mat_Stage", new Color(0.36f, 0.6f, 0.95f));
        Camera camera = roots.Select(r => r.GetComponentInChildren<Camera>(true)).FirstOrDefault(c => c != null);
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.77f, 0.98f);
        }

        // One scale for the whole kit, taken from the desk, so the furniture stays in proportion.
        float kit = DeskHeight / Mathf.Max(0.01f, ModelHeight("desk"));
        report.AppendLine("Kit scale x" + kit.ToString("0.000"));

        // Left: work desk with computer, keyboard, chair and a big plant.
        Transform desk = Place(props, "desk", new Vector3(-5.6f, 0f, 4.3f), 180f, kit);
        Vector3 deskTop = TopCenter(desk);
        Place(props, "computerScreen", deskTop + new Vector3(0.1f, 0f, 0.1f), 180f, kit);
        Place(props, "computerKeyboard", deskTop + new Vector3(0.1f, 0f, -0.25f), 180f, kit);
        Place(props, "books", deskTop + new Vector3(-0.55f, 0f, 0.05f), 160f, kit);
        Place(props, "chairDesk", new Vector3(-5.5f, 0f, 3.3f), 10f, kit);
        Place(props, "pottedPlant", new Vector3(-7.3f, 0f, 4.6f), 0f, kit * 1.2f);
        Place(props, "plantSmall2", deskTop + new Vector3(0.7f, 0f, 0.1f), 0f, kit);

        // Right: filing cabinets, bookcase, coffee corner and plants.
        Transform cabinet = Place(props, "kitchenCabinetDrawer", new Vector3(4.6f, 0f, 4.8f), 180f, kit);
        Place(props, "plantSmall1", TopCenter(cabinet), 0f, kit);
        Transform cabinet2 = Place(props, "kitchenCabinetDrawer", new Vector3(5.5f, 0f, 4.8f), 180f, kit);
        Place(props, "books", TopCenter(cabinet2), 200f, kit);
        Place(props, "bookcaseClosedWide", new Vector3(7f, 0f, 5.1f), 180f, kit);
        Transform side = Place(props, "sideTable", new Vector3(8.6f, 0f, 4.4f), 180f, kit);
        Place(props, "kitchenCoffeeMachine", TopCenter(side), 180f, kit);
        Place(props, "pottedPlant", new Vector3(3.5f, 0f, 5.2f), 30f, kit);

        // Far corners so wide phones do not show empty floor.
        Place(props, "plantSmall3", new Vector3(-8.5f, 0f, 5f), 0f, kit * 1.3f);
        Place(props, "lampSquareFloor", new Vector3(-3.9f, 0f, 5.3f), 0f, kit);
        report.AppendLine("Placed " + props.childCount + " props");
    }

    // ---------- props ----------
    static GameObject Model(string name)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "/" + name + ".fbx");
        if (model == null) throw new InvalidOperationException("Missing prop " + PropFolder + "/" + name + ".fbx");
        return model;
    }

    static float ModelHeight(string name)
    {
        GameObject instance = UnityEngine.Object.Instantiate(Model(name));
        float height = Bounds(instance).size.y;
        UnityEngine.Object.DestroyImmediate(instance);
        return height;
    }

    static Transform Place(Transform parent, string name, Vector3 position, float yaw, float scale)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(Model(name));
        instance.transform.SetParent(parent, false);
        instance.transform.localScale = Vector3.one * scale;
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        instance.transform.position = position;
        Bounds bounds = Bounds(instance);
        instance.transform.position += new Vector3(position.x - bounds.center.x, position.y - bounds.min.y, position.z - bounds.center.z);
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(LitCopy).ToArray();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        instance.isStatic = true;
        return instance.transform;
    }

    static Vector3 TopCenter(Transform prop)
    {
        Bounds bounds = Bounds(prop.gameObject);
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    static Bounds Bounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    // Kenney materials import with the built-in shader (pink under URP): make URP copies with the same colour.
    static Material LitCopy(Material source)
    {
        if (source == null) return null;
        if (source.shader != null && source.shader.name.StartsWith("Universal Render Pipeline")) return source;
        Color color = source.HasProperty("_Color") ? source.color : Color.white;
        Material material = FlatMaterial("Mat_Office_" + source.name, color);
        if (source.HasProperty("_MainTex") && source.mainTexture != null) material.SetTexture("_BaseMap", source.mainTexture);
        return material;
    }

    static Material FlatMaterial(string name, Color color)
    {
        EnsureFolder(MaterialFolder);
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Light-blue tiles with white grout, 1 tile per world unit (the Ground plane is 40 x 40).
    static Material FloorMaterial()
    {
        const int size = 256;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true);
        Color tile = new Color(0.45f, 0.68f, 0.98f), grout = new Color(0.86f, 0.93f, 1f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool line = x < 5 || y < 5 || x >= size - 4 || y >= size - 4;
                float shade = 1f - 0.05f * ((float)y / size);
                texture.SetPixel(x, y, line ? grout : tile * shade);
            }
        texture.Apply();
        File.WriteAllBytes(Path.Combine(ProjectRoot, FloorTexturePath), texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(FloorTexturePath);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(FloorTexturePath);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();

        Material material = FlatMaterial("Mat_OfficeFloor", Color.white);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FloorTexturePath));
        material.SetTextureScale("_BaseMap", new Vector2(40f, 40f));
        material.SetFloat("_Smoothness", 0.4f);
        return material;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
