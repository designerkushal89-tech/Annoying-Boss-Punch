using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class AnnoyingBossPunchSetup
{
    private const string Root = "Assets/_Game";
    private const string ScenePath = Root + "/Scenes/Prototype.unity";
    private const string MaterialsPath = Root + "/Art/Materials";

    [MenuItem("Annoying Boss Punch/Build Phase 0 Prototype Scene")]
    public static void BuildPrototype()
    {
        EnsureFolder("Assets/_Game");
        EnsureFolder(Root + "/Scenes");
        EnsureFolder(MaterialsPath);
        EnsureFolder(Root + "/Art/Models");

        EnsureLayer("Enemy");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material groundMat = CreateMaterial("Mat_PrototypeGround", new Color(0.72f, 0.82f, 0.90f));
        Material bossMat = CreateMaterial("Mat_PrototypeBoss", new Color(0.95f, 0.72f, 0.12f));
        Material armMat = CreateMaterial("Mat_PrototypeArm", new Color(0.88f, 0.67f, 0.48f));
        Material gloveMat = CreateMaterial("Mat_PrototypeGlove", new Color(0.88f, 0.06f, 0.06f));

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(4f, 1f, 4f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        Material wallMat = CreateMaterial("Mat_PrototypeBackdrop", new Color(0.18f, 0.28f, 0.42f));
        GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backdrop.name = "Arena_Backdrop";
        backdrop.transform.position = new Vector3(0f, 3.5f, 6f);
        backdrop.transform.localScale = new Vector3(18f, 7f, 0.5f);
        backdrop.GetComponent<Renderer>().sharedMaterial = wallMat;
        GameObject stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stage.name = "Boss_Stage";
        stage.transform.position = new Vector3(0f, 0.18f, 2.4f);
        stage.transform.localScale = new Vector3(7f, 0.18f, 2.4f);
        stage.GetComponent<Renderer>().sharedMaterial = CreateMaterial("Mat_Stage", new Color(0.22f, 0.50f, 0.68f));

        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject cameraObj = new GameObject("Main Camera");
        cameraObj.tag = "MainCamera";
        Camera cam = cameraObj.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cameraObj.AddComponent<AudioListener>();
        cameraObj.transform.position = new Vector3(0f, 2.2f, -7f);
        cameraObj.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.68f, 0.81f, 0.90f);

        for (int i = 0; i < 3; i++)
        {
            GameObject boss = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            boss.name = "Boss_" + (i + 1);
            boss.layer = LayerMask.NameToLayer("Enemy");
            boss.transform.position = new Vector3((i - 1) * 2.25f, 1.15f, 2.4f);
            boss.transform.localScale = new Vector3(0.9f, 1.15f, 0.9f);
            boss.GetComponent<Renderer>().sharedMaterial = CreateMaterial("Mat_Boss_" + (i + 1), i == 0 ? new Color(0.96f, 0.62f, 0.12f) : i == 1 ? new Color(0.22f, 0.72f, 0.48f) : new Color(0.82f, 0.30f, 0.42f));
            Rigidbody bossBody = boss.AddComponent<Rigidbody>();
            bossBody.mass = 5f;
            bossBody.interpolation = RigidbodyInterpolation.Interpolate;
            bossBody.isKinematic = true;
            boss.AddComponent<PrototypeBossTarget>();
        }

        GameObject armPivot = new GameObject("ArmPivot");
        armPivot.transform.SetParent(cameraObj.transform, false);
        armPivot.transform.localPosition = new Vector3(0.52f, -0.42f, 0.65f);

        GameObject arm = new GameObject("StretchArm");
        arm.transform.SetParent(armPivot.transform, false);
        arm.transform.localPosition = Vector3.zero;
        arm.transform.localScale = new Vector3(0.18f, 0.18f, 0.55f);
        MeshFilter mf = arm.AddComponent<MeshFilter>();
        mf.sharedMesh = CreateBasePivotMesh();
        MeshRenderer mr = arm.AddComponent<MeshRenderer>();
        mr.sharedMaterial = armMat;

        GameObject glove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glove.name = "BoxingGlove";
        glove.transform.SetParent(armPivot.transform, false);
        glove.transform.localPosition = new Vector3(0f, 0f, 0.55f);
        glove.transform.localScale = new Vector3(0.42f, 0.36f, 0.42f);
        Object.DestroyImmediate(glove.GetComponent<Collider>());
        glove.GetComponent<Renderer>().sharedMaterial = gloveMat;

        GameObject managers = new GameObject("_Managers");
        PunchController punch = managers.AddComponent<PunchController>();
        punch.cam = cam;
        punch.armPivot = armPivot.transform;
        punch.arm = arm.transform;
        punch.glove = glove.transform;
        punch.hitMask = 1 << LayerMask.NameToLayer("Enemy");
        punch.force = 24f;
        punch.upBias = 0.5f;
        punch.outTime = 0.08f;
        punch.backTime = 0.15f;
        punch.maxReach = 40f;

        GameObject hud = new GameObject("PrototypeHUD");
        hud.AddComponent<PrototypeHUD>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        if (!System.Array.Exists(EditorBuildSettings.scenes, s => s.path == ScenePath))
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        PlayerSettings.companyName = "Annoying Boss Punch";
        PlayerSettings.productName = "Annoying Boss Punch";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.annoyingbosspunch.game");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        Selection.activeGameObject = GameObject.Find("Boss_1");
        Debug.Log("Phase 0 prototype scene created: " + ScenePath +
                  ". Press Play and click/tap the boss to test the placeholder punch.");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Material CreateMaterial(string name, Color color)
    {
        string path = MaterialsPath + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateBasePivotMesh()
    {
        string path = Root + "/Art/Models/StretchArm_BasePivot.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        // Unit box whose length runs from local Z=0 to Z=1 (pivot at the wrist).
        Vector3[] v = {
            new Vector3(-0.5f,-0.5f,0), new Vector3(0.5f,-0.5f,0),
            new Vector3(0.5f,0.5f,0), new Vector3(-0.5f,0.5f,0),
            new Vector3(-0.5f,-0.5f,1), new Vector3(0.5f,-0.5f,1),
            new Vector3(0.5f,0.5f,1), new Vector3(-0.5f,0.5f,1)
        };
        int[] tris = {
            0,2,1, 0,3,2, 4,5,6, 4,6,7,
            0,1,5, 0,5,4, 1,2,6, 1,6,5,
            2,3,7, 2,7,6, 3,0,4, 3,4,7
        };
        Mesh mesh = new Mesh();
        mesh.name = "StretchArm_BasePivot";
        mesh.vertices = v;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static void EnsureLayer(string layerName)
    {
        if (LayerMask.NameToLayer(layerName) != -1) return;
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return;
            }
        }
        Debug.LogWarning("No free User Layer slot available for " + layerName);
    }
}
