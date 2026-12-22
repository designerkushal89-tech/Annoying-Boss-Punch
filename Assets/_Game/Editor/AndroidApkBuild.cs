using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds Builds/AnnoyingBossPunch.apk from the scenes enabled in Build Settings.
// The previous APK is kept as Builds/AnnoyingBossPunch_<date>.apk. A summary is written to Logs/AndroidBuild.txt.
[InitializeOnLoad]
public static class AndroidApkBuild
{
    const string ApkPath = "Builds/AnnoyingBossPunch.apk";
    const string PendingFileName = "AndroidApkBuild.pending";

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    static AndroidApkBuild()
    {
        string pending = Path.Combine(ProjectRoot, "ProjectSettings", PendingFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(pending);
            Build();
        };
    }

    [MenuItem("Annoying Boss Punch/Build Android APK")]
    static void Build()
    {
        StringBuilder summary = new StringBuilder();
        summary.AppendLine("Android APK build " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        try
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Active build target is " + EditorUserBuildSettings.activeBuildTarget + ", not Android.");

            // Include 32-bit ARMv7 so older phones (e.g. Galaxy M10) can install the APK.
            PlayerSettings.productName = "Annoying Uncle Punch";
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No scenes are enabled in Build Settings.");

            string fullApk = Path.Combine(ProjectRoot, ApkPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullApk));
            if (File.Exists(fullApk))
            {
                string kept = Path.Combine(Path.GetDirectoryName(fullApk), "AnnoyingBossPunch_" + File.GetLastWriteTime(fullApk).ToString("yyyyMMdd_HHmm") + ".apk");
                if (!File.Exists(kept)) File.Move(fullApk, kept);
                else File.Delete(fullApk);
                summary.AppendLine("Previous APK kept as " + Path.GetFileName(kept));
            }

            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullApk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            summary.AppendLine("Scenes: " + string.Join(", ", scenes));
            summary.AppendLine("Result: " + report.summary.result);
            summary.AppendLine("Errors: " + report.summary.totalErrors + ", warnings: " + report.summary.totalWarnings);
            summary.AppendLine("Build time: " + report.summary.totalTime.TotalSeconds.ToString("0") + " s");
            if (File.Exists(fullApk)) summary.AppendLine("APK: " + ApkPath + " (" + new FileInfo(fullApk).Length + " bytes)");
            foreach (BuildStep step in report.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        summary.AppendLine("  error: " + message.content.Split('\n')[0]);
        }
        catch (Exception exception)
        {
            summary.AppendLine("Result: Failed");
            summary.AppendLine("  error: " + exception.Message);
            Debug.LogException(exception);
        }

        string logPath = Path.Combine(ProjectRoot, "Logs", "AndroidBuild.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));
        File.WriteAllText(logPath, summary.ToString());
        Debug.Log(summary.ToString());
    }
}
