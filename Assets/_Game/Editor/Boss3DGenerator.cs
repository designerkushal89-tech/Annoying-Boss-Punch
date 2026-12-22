using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// Runs Tools/Boss3D/Generate_Boss_Character.py in Blender (background, no window) and imports the result:
// Assets/_Game/Art/Models/Boss3D/AnnoyingBossPunch_Boss.fbx (+ .blend), set to Humanoid.
// Needs Blender 3.6+ installed (looks in Program Files\Blender Foundation, or set BLENDER_EXE).
// Report: Logs/Boss3DGenerator.txt, Blender output: Logs/Boss3DGenerator_blender.log.
public static class Boss3DGenerator
{
    const string OutFolder = "Assets/_Game/Art/Models/Boss3D";
    const string FbxPath = OutFolder + "/AnnoyingBossPunch_Boss.fbx";

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    [MenuItem("Annoying Boss Punch/14. Generate Boss 3D Model (Blender)")]
    public static void Run()
    {
        StringBuilder report = new StringBuilder();
        report.AppendLine("Boss 3D generator " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Directory.CreateDirectory(Path.Combine(ProjectRoot, "Logs"));
        try
        {
            string blender = FindBlender();
            if (blender == null) throw new InvalidOperationException("Blender not found. Install Blender 4.x from blender.org or set BLENDER_EXE.");
            string script = Path.Combine(ProjectRoot, "Tools", "Boss3D", "Generate_Boss_Character.py");
            if (!File.Exists(script)) throw new FileNotFoundException("Missing " + script);
            string outDir = Path.Combine(ProjectRoot, OutFolder);
            // Fresh import every time: an FBX re-exported over the old one keeps the old avatar skeleton
            // (bone positions from the previous model), which throws Rig mis-match errors and breaks animation.
            if (AssetDatabase.LoadMainAssetAtPath(FbxPath) != null)
            {
                AssetDatabase.DeleteAsset(FbxPath);
                report.AppendLine("Removed previous FBX import (fresh avatar)");
            }
            Directory.CreateDirectory(outDir);
            report.AppendLine("Blender: " + blender);

            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = blender,
                Arguments = "--background --factory-startup --python \"" + script + "\" -- \"" + outDir + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            string output;
            int exitCode;
            EditorUtility.DisplayProgressBar("Boss 3D", "Blender is building the boss...", 0.4f);
            using (Process process = Process.Start(info))
            {
                string stdout = process.StandardOutput.ReadToEnd();
                string stderr = process.StandardError.ReadToEnd();
                process.WaitForExit(180000);
                exitCode = process.HasExited ? process.ExitCode : -1;
                output = stdout + "\n--- stderr ---\n" + stderr;
            }
            File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "Boss3DGenerator_blender.log"), output);
            report.AppendLine("Blender exit code " + exitCode);
            string errorLine = output.Split('\n').FirstOrDefault(l => l.Contains("Error") || l.Contains("Traceback"));
            if (errorLine != null) report.AppendLine("Blender says: " + errorLine.Trim());

            string fbxFull = Path.Combine(ProjectRoot, FbxPath);
            if (!File.Exists(fbxFull)) throw new InvalidOperationException("FBX was not created (see Logs/Boss3DGenerator_blender.log)");
            report.AppendLine("FBX: " + FbxPath + " (" + new FileInfo(fbxFull).Length / 1024 + " KB)");

            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceSynchronousImport);
            ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer != null)
            {
                // Rebuild the avatar's rest skeleton from the freshly exported model, so a regenerated FBX never
                // keeps the previous model's bone positions ("Avatar Rig Configuration mis-match").
                importer.bakeAxisConversion = true;   // Blender is Z-up: bake the -90 X into the mesh/bones, root stays identity
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = false;
                importer.SaveAndReimport();
                GameObject rest = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
                HumanDescription description = importer.humanDescription;
                if (rest != null && description.human != null && description.human.Length > 0)
                {
                    description.skeleton = rest.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
                    {
                        name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
                    }).ToArray();
                    importer.humanDescription = description;
                    report.AppendLine("Avatar skeleton refreshed: " + description.skeleton.Length + " transforms");
                }
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
                report.AppendLine("Humanoid avatar: " + (avatar == null ? "missing" : avatar.isValid && avatar.isHuman ? "valid" : "NOT valid (check bone mapping)"));
            }
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (model != null)
            {
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds();
                foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
                report.AppendLine("Model: " + renderers.Length + " mesh parts, height " + b.size.y.ToString("0.00") + " units");
                Selection.activeObject = model;
                EditorGUIUtility.PingObject(model);
            }
            report.AppendLine("RESULT: OK");
        }
        catch (Exception exception)
        {
            report.AppendLine("RESULT: FAILED " + exception.Message);
            Debug.LogException(exception);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "Boss3DGenerator.txt"), report.ToString());
        Debug.Log("[Boss3D] " + report.ToString().Replace("\n", " | "));
    }

    [MenuItem("Annoying Boss Punch/15. Render Boss 3D Preview")]
    public static void RenderPreview()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (model == null) { Debug.LogError("No " + FbxPath); return; }
        PreviewRenderUtility preview = new PreviewRenderUtility();
        try
        {
            GameObject instance = preview.InstantiatePrefabInScene(model);
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            preview.camera.fieldOfView = 30f;
            preview.camera.nearClipPlane = 0.1f;
            preview.camera.farClipPlane = 100f;
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(0.55f, 0.77f, 0.98f);
            preview.lights[0].intensity = 1.3f;
            preview.lights[0].transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            preview.lights[1].intensity = 0.8f;
            preview.ambientColor = new Color(0.45f, 0.45f, 0.5f);
            float distance = b.size.y * 2.1f;
            float[] yaws = { 180f, 215f, 270f };
            for (int i = 0; i < yaws.Length; i++)
            {
                Vector3 dir = Quaternion.Euler(8f, yaws[i], 0f) * Vector3.forward;
                preview.BeginStaticPreview(new Rect(0, 0, 900, 1000));
                preview.camera.transform.position = b.center - dir * distance;
                preview.camera.transform.LookAt(b.center);
                preview.Render(true);
                Texture2D shot = preview.EndStaticPreview();
                File.WriteAllBytes(Path.Combine(ProjectRoot, "Logs", "Boss3D_preview_" + i + ".png"), shot.EncodeToPNG());
                Object.DestroyImmediate(shot);
            }
            Debug.Log("[Boss3D] Preview: Logs/Boss3D_preview_0..2.png");
        }
        finally
        {
            preview.Cleanup();
        }
    }

    static string FindBlender()
    {
        string env = Environment.GetEnvironmentVariable("BLENDER_EXE");
        if (!string.IsNullOrEmpty(env) && File.Exists(env)) return env;
        string[] roots =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
        };
        foreach (string root in roots.Where(r => !string.IsNullOrEmpty(r)))
        {
            string foundation = Path.Combine(root, "Blender Foundation");
            if (!Directory.Exists(foundation)) continue;
            string exe = Directory.GetDirectories(foundation).OrderByDescending(d => d)
                .Select(d => Path.Combine(d, "blender.exe")).FirstOrDefault(File.Exists);
            if (exe != null) return exe;
        }
        return null;
    }
}
