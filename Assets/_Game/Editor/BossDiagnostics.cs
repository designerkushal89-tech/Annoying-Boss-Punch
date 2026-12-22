using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Writes Logs/BossDiagnostics.txt: every RagdollEnemy in the open scenes (use it in Play mode) with its
// position, active state, renderers and their bounds, plus the Boss3D prefab's own renderer bounds.
public static class BossDiagnostics
{
    [MenuItem("Annoying Boss Punch/Test: Boss Diagnostics")]
    static void Run()
    {
        var sb = new StringBuilder();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/RagdollEnemy_Boss3D.prefab");
        sb.AppendLine("Prefab: " + (prefab != null ? prefab.name : "MISSING"));
        if (prefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Dump(inst, sb);
            Object.DestroyImmediate(inst);
        }
        foreach (RagdollEnemy e in Object.FindObjectsByType<RagdollEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None).Take(6))
            Dump(e.gameObject, sb);
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "BossDiagnostics.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log("[BossDiagnostics] " + path);
    }

    static void Dump(GameObject go, StringBuilder sb)
    {
        var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
        sb.AppendLine("== " + go.name + " active=" + go.activeInHierarchy + " pos=" + go.transform.position + " lossy=" + go.transform.lossyScale
            + " source=" + (src != null ? AssetDatabase.GetAssetPath(src) : "none"));
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        sb.AppendLine("   renderers=" + rs.Length + " enabled=" + rs.Count(r => r.enabled && r.gameObject.activeInHierarchy));
        foreach (Renderer r in rs.Take(4))
        {
            var mf = r.GetComponent<MeshFilter>();
            sb.AppendLine("   " + r.name + " bounds=" + r.bounds.center + " size=" + r.bounds.size + " mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + "/" + mf.sharedMesh.vertexCount : "NONE")
                + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "NONE") + " layer=" + LayerMask.LayerToName(r.gameObject.layer));
        }
        Animator a = go.GetComponentInChildren<Animator>();
        if (a != null)
        {
            Transform hips = a.isHuman ? a.GetBoneTransform(HumanBodyBones.Hips) : null;
            sb.AppendLine("   animator human=" + a.isHuman + " avatarValid=" + (a.avatar != null && a.avatar.isValid) + " hips=" + (hips != null ? hips.position.ToString() : "none"));
        }
    }
}
