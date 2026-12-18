using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Swaps the Quaternius office boss for a Low Poly Office (PolygonalMind) character in all 50 levels.
// The pack's FBX files are already Humanoid, so the existing Mixamo clips in Boss.controller retarget directly.
// Builds Prefabs/Characters/RagdollEnemy_LowPolyBoss.prefab (URP material from the pack texture, ragdoll, idle variety),
// sized like the previous boss, then migrates the levels. Runs once when ProjectSettings/LowPolyBossSetup.pending
// exists (or from the menu). Report: Logs/LowPolyBossSetup.txt.
[InitializeOnLoad]
public static class LowPolyBossSetup
{
    const string Pending = "LowPolyBossSetup.pending";
    const string ModelPath = "Assets/PolygonalMind/LowPolyOffice/Characters/mesh_office_m_boss01.fbx";
    const string TexturePath = "Assets/PolygonalMind/LowPolyOffice/Characters/Textures/texture_01.png";
    const string MaterialPath = "Assets/_Game/Art/Materials/LowPolyBoss.mat";
    const string ControllerPath = "Assets/_Game/Art/Animations/Boss.controller";
    const string NewPrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_LowPolyBoss.prefab";
    static string Root => Directory.GetParent(Application.dataPath).FullName;

    static LowPolyBossSetup()
    {
        string pending = Path.Combine(Root, "ProjectSettings", Pending);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(pending);
            Run();
        };
    }

    [MenuItem("Annoying Boss Punch/11. Swap In Low Poly Office Boss")]
    public static void Run()
    {
        StringBuilder report = OfficeBossSetup.Report;
        report.Clear();
        report.AppendLine("Low poly boss setup " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) throw new InvalidOperationException("Missing " + ModelPath);
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            GameObject oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OfficeBossSetup.NewPrefabPath);
            if (oldPrefab == null) throw new InvalidOperationException("Missing " + OfficeBossSetup.NewPrefabPath);

            Material material = BuildMaterial();
            GameObject prefab = BuildPrefab(model, material, controller, oldPrefab, report);
            int swapped = OfficeBossSetup.MigrateLevels(oldPrefab, prefab);
            report.AppendLine("Swapped " + swapped + " boss instances.");
            report.AppendLine("RESULT: OK");
        }
        catch (Exception e)
        {
            report.AppendLine("RESULT: FAILED " + e);
            Debug.LogException(e);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(Root, "Logs", "LowPolyBossSetup.txt"), report.ToString());
        Debug.Log("[LowPolyBoss] " + report.ToString().Replace("\n", " | "));
    }

    static Material BuildMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.2f);
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject BuildPrefab(GameObject model, Material material, RuntimeAnimatorController controller, GameObject oldPrefab, StringBuilder report)
    {
        if (!HumanoidRagdollWizard.TryBuildRagdollForAutomation(model, out GameObject body, out string error))
            throw new InvalidOperationException(error);
        PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();

        RagdollEnemy built = body.GetComponent<RagdollEnemy>();
        Animator animator = built.animator;
        Rigidbody pelvis = built.pelvis;
        UnityEngine.Object.DestroyImmediate(built);
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        GameObject root = new GameObject("RagdollEnemy_LowPolyBoss");
        root.layer = LayerMask.NameToLayer("Enemy");
        body.transform.SetParent(root.transform, false);
        body.name = "LowPolyBoss";

        // Same height and feet position as the previous boss, so every level keeps its framing.
        GameObject oldInstance = (GameObject)PrefabUtility.InstantiatePrefab(oldPrefab);
        oldInstance.transform.localScale = Vector3.one;
        Bounds oldBounds = RenderBounds(oldInstance);
        UnityEngine.Object.DestroyImmediate(oldInstance);
        Bounds nb = RenderBounds(root);
        float scale = oldBounds.size.y / Mathf.Max(0.01f, nb.size.y);
        body.transform.localScale = Vector3.one * scale;
        nb = RenderBounds(root);
        body.transform.localPosition = new Vector3(0f, oldBounds.min.y - nb.min.y, 0f);
        report.AppendLine("Old height " + oldBounds.size.y.ToString("0.00") + ", new model scaled x" + scale.ToString("0.000"));

        RagdollEnemy enemy = root.AddComponent<RagdollEnemy>();
        enemy.animator = animator;
        enemy.pelvis = pelvis;
        enemy.hitsToKO = 1;
        root.AddComponent<BossIdleVariety>().animator = animator;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, NewPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        report.AppendLine("Saved " + NewPrefabPath);
        return prefab;
    }

    static Bounds RenderBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
