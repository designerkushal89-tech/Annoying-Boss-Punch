using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Swaps the Low Poly Office boss for the Blender-generated yellow boss (Tools/Boss3D) in all 50 levels.
// Builds Prefabs/Characters/RagdollEnemy_Boss3D.prefab: URP Lit materials from the FBX colours, ragdoll,
// Boss.controller (Mixamo clips retarget through the Humanoid avatar), idle variety; sized and placed like the
// current boss so every level keeps its framing. Level prefabs are backed up to ProjectBackups/Boss3DSwap_<time>
// first. Report: Logs/Boss3DSwapSetup.txt. Revert: copy the backed up Level_*.prefab files back.
public static class Boss3DSwapSetup
{
    const string ModelPath = "Assets/_Game/Art/Models/Boss3D/AnnoyingBossPunch_Boss.fbx";
    const string MaterialFolder = "Assets/_Game/Art/Materials/Boss3D";
    const string ControllerPath = "Assets/_Game/Art/Animations/Boss.controller";
    const string CurrentPrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_LowPolyBoss.prefab";
    const string NewPrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Boss3D.prefab";
    const string RebuildPrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Boss3D_rebuild.prefab";
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    static string Root => Directory.GetParent(Application.dataPath).FullName;

    [MenuItem("Annoying Boss Punch/16. Swap In Boss 3D (yellow boss)")]
    public static void Run()
    {
        StringBuilder report = OfficeBossSetup.Report;
        report.Clear();
        report.AppendLine("Boss3D swap " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) throw new InvalidOperationException("Missing " + ModelPath + " (run menu 14 first)");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (controller == null) throw new InvalidOperationException("Missing " + ControllerPath);
            // First run swaps the low poly boss out; later runs (after the Blender model changes) replace the
            // previous Boss3D prefab, then move the new one onto the same path so it keeps one name.
            GameObject current = AssetDatabase.LoadAssetAtPath<GameObject>(NewPrefabPath);
            bool rebuild = current != null;
            if (!rebuild) current = AssetDatabase.LoadAssetAtPath<GameObject>(CurrentPrefabPath);
            if (current == null) throw new InvalidOperationException("Missing " + CurrentPrefabPath);
            report.AppendLine(rebuild ? "Rebuild: replacing previous Boss3D prefab" : "First swap: replacing low poly boss");

            BackupLevels(report);
            GameObject prefab = BuildPrefab(model, controller, current, rebuild ? RebuildPrefabPath : NewPrefabPath, report);
            int swapped = OfficeBossSetup.MigrateLevels(current, prefab);
            if (rebuild)
            {
                AssetDatabase.DeleteAsset(NewPrefabPath);
                string moveError = AssetDatabase.MoveAsset(RebuildPrefabPath, NewPrefabPath);
                if (!string.IsNullOrEmpty(moveError)) throw new InvalidOperationException(moveError);
            }
            report.AppendLine("Swapped " + swapped + " boss instances.");
            if (swapped == 0) report.AppendLine("WARN: no level used " + CurrentPrefabPath);
            report.AppendLine("RESULT: OK");
        }
        catch (Exception e)
        {
            report.AppendLine("RESULT: FAILED " + e);
            Debug.LogException(e);
        }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Path.Combine(Root, "Logs"));
        File.WriteAllText(Path.Combine(Root, "Logs", "Boss3DSwapSetup.txt"), report.ToString());
        Debug.Log("[Boss3DSwap] " + report.ToString().Replace("\n", " | "));
    }

    static void BackupLevels(StringBuilder report)
    {
        string dest = Path.Combine(Root, "ProjectBackups", "Boss3DSwap_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(dest);
        int n = 0;
        foreach (string file in Directory.GetFiles(Path.Combine(Root, LevelFolder), "Level_*.prefab*"))
        {
            File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);
            n++;
        }
        report.AppendLine("Backed up " + n + " level files to " + dest);
    }

    static Material UrpMaterial(Material source)
    {
        EnsureFolder(MaterialFolder);
        string name = source != null ? source.name : "Boss3D_Default";
        string path = MaterialFolder + "/" + string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_')) + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        Color c = Color.gray;
        if (source != null)
        {
            if (source.HasProperty("_BaseColor")) c = source.GetColor("_BaseColor");
            else if (source.HasProperty("_Color")) c = source.GetColor("_Color");
        }
        c.a = 1f;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", name.Contains("Eye") || name.Contains("Shoe") || name.Contains("Buckle") ? 0.6f : 0.25f);
        m.SetFloat("_Metallic", name.Contains("Buckle") ? 0.8f : 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject BuildPrefab(GameObject model, RuntimeAnimatorController controller, GameObject current, string savePath, StringBuilder report)
    {
        if (!HumanoidRagdollWizard.TryBuildRagdollForAutomation(model, out GameObject body, out string error))
            throw new InvalidOperationException(error);
        PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        var cache = new Dictionary<Material, Material>();
        int renderers = 0;
        foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials = r.sharedMaterials.Select(src =>
            {
                if (src == null) return UrpMaterial(null);
                if (!cache.TryGetValue(src, out Material m)) cache[src] = m = UrpMaterial(src);
                return m;
            }).ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderers++;
        }
        report.AppendLine("Renderers " + renderers + ", materials " + cache.Count + ": " + string.Join(", ", cache.Values.Select(m => m.name)));

        RagdollEnemy built = body.GetComponent<RagdollEnemy>();
        Animator animator = built.animator;
        Rigidbody pelvis = built.pelvis;
        Object.DestroyImmediate(built);
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        GameObject root = new GameObject("RagdollEnemy_Boss3D");
        root.layer = LayerMask.NameToLayer("Enemy");
        body.transform.SetParent(root.transform, false);
        body.name = "Boss3D";

        // Face toward +Z like the other bosses (Unity humanoid convention).
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform mouth = body.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Open_Mouth"));
        if (head != null && mouth != null)
        {
            Renderer mr = mouth.GetComponent<Renderer>();
            Vector3 mouthPos = mr != null ? mr.bounds.center : mouth.position;
            float faceZ = root.transform.InverseTransformPoint(mouthPos).z - root.transform.InverseTransformPoint(head.position).z;
            if (faceZ < 0f) body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            report.AppendLine("Face offset z " + faceZ.ToString("0.00") + (faceZ < 0f ? " -> turned 180" : " -> already +Z"));
        }

        // Size reference is always the low poly boss (the levels were framed for it). A previous Boss3D prefab
        // can't be measured: after the FBX is regenerated its old mesh references are gone.
        GameObject reference = AssetDatabase.LoadAssetAtPath<GameObject>(CurrentPrefabPath) ?? current;
        GameObject currentInstance = (GameObject)PrefabUtility.InstantiatePrefab(reference);
        currentInstance.transform.localScale = Vector3.one;
        Bounds oldBounds = RenderBounds(currentInstance);
        Object.DestroyImmediate(currentInstance);
        if (oldBounds.size.y < 0.5f) oldBounds = new Bounds(new Vector3(0f, 0.96f, 0f), new Vector3(1f, 1.92f, 1f));
        // Measure the unanimated model (the ragdoll builder already posed the instance with the avatar, which
        // changes its height). The FBX origin is at the feet, and the Animator keeps the feet on the root at
        // runtime, so only the scale changes; the body stays at the root.
        GameObject raw = (GameObject)PrefabUtility.InstantiatePrefab(model);
        Bounds nb = RenderBounds(raw);
        Object.DestroyImmediate(raw);
        float scale = oldBounds.size.y / Mathf.Max(0.01f, nb.size.y);
        body.transform.localScale = body.transform.localScale * scale;   // keep the FBX root scale
        body.transform.localPosition = Vector3.zero;
        report.AppendLine("Model rest height " + nb.size.y.ToString("0.00") + ", feet at " + nb.min.y.ToString("0.00"));
        report.AppendLine("Current boss height " + oldBounds.size.y.ToString("0.00") + ", Boss3D scaled x" + scale.ToString("0.000"));

        RagdollEnemy enemy = root.AddComponent<RagdollEnemy>();
        enemy.animator = animator;
        enemy.pelvis = pelvis;
        enemy.hitsToKO = 1;
        root.AddComponent<BossIdleVariety>().animator = animator;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
        Object.DestroyImmediate(root);
        report.AppendLine("Saved " + savePath);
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

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
