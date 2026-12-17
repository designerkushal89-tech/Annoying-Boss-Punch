using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Wires the Phase 4 production UI and feedback into Prototype.unity:
// UIManager, AudioManager (+AudioSource) and HitFeedback on _Managers, LevelManager.ui,
// a URP particle material for hit sparks, and the old IMGUI PrototypeHUD disabled.
[InitializeOnLoad]
public static class ProductionUISetup
{
    const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";
    const string SparkMaterialPath = "Assets/_Game/Prefabs/Props/Mat_HitSpark.mat";
    const string SetupRequestFileName = "ProductionUISetup.pending";

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    static ProductionUISetup()
    {
        string pending = Path.Combine(ProjectRoot, "ProjectSettings", SetupRequestFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(pending)) File.Delete(pending);
            Apply();
        };
    }

    [MenuItem("Annoying Boss Punch/10. Set Up Production UI and Feedback")]
    static void Apply()
    {
        try
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else if (scene.isDirty) EditorSceneManager.SaveScene(scene);

            string backupDir = Path.Combine(ProjectRoot, "ProjectBackups", "ProductionUI_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(backupDir);
            File.Copy(Path.Combine(ProjectRoot, ScenePath), Path.Combine(backupDir, "Prototype.unity"), true);

            GameObject managers = GameObject.Find("_Managers");
            if (managers == null) throw new InvalidOperationException("_Managers was not found in " + ScenePath);
            LevelManager levelManager = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
            if (levelManager == null) throw new InvalidOperationException("LevelManager was not found in " + ScenePath);

            UIManager ui = GetOrAdd<UIManager>(managers);
            GetOrAdd<AudioManager>(managers);
            HitFeedback feedback = GetOrAdd<HitFeedback>(managers);
            feedback.sparkMaterial = SparkMaterial();
            EditorUtility.SetDirty(feedback);

            levelManager.ui = ui;
            EditorUtility.SetDirty(levelManager);

            PrototypeHUD oldHud = UnityEngine.Object.FindFirstObjectByType<PrototypeHUD>(FindObjectsInactive.Include);
            if (oldHud != null) oldHud.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Production UI and feedback set up in " + ScenePath + ". Scene backup: " + backupDir);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Production UI setup failed", exception.Message, "OK");
        }
    }

    static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    static Material SparkMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
        if (material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) throw new InvalidOperationException("No particle shader found for hit sparks.");
        material = new Material(shader) { color = new Color(1f, 0.85f, 0.3f) };
        AssetDatabase.CreateAsset(material, SparkMaterialPath);
        return material;
    }
}
