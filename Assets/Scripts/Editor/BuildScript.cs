using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EscapeCode.EditorTools
{
    /// <summary>
    /// Windows 64-bit player build (Mono). Output: &lt;project&gt;/Builds/Windows/EscapeCode.exe
    /// Menu: EscapeCode > 3. Build Windows Player.
    /// Batch: Unity -batchmode -projectPath . -executeMethod EscapeCode.EditorTools.BuildScript.BatchBuildWindows -quit
    /// </summary>
    public static class BuildScript
    {
        public const string OutputFolder = "Builds/Windows";
        public static string ExePath => Path.GetFullPath(Path.Combine(OutputFolder, "EscapeCode.exe"));

        [MenuItem("EscapeCode/3. Build Windows Player", priority = 3)]
        public static void BuildWindowsMenu()
        {
            bool ok = BuildWindows();
            EditorUtility.DisplayDialog("EscapeCode", ok ? "Build succeeded:\n" + ExePath : "Build failed. See the Console.", "OK");
            if (ok) EditorUtility.RevealInFinder(ExePath);
        }

        public static void BatchBuildWindows()
        {
            bool ok = false;
            try
            {
                ok = BuildWindows();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool BuildWindows()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[EscapeCode] No scenes in build settings. Run EscapeCode > 1. Build Everything first.");
                return false;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ExePath));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[EscapeCode] Windows build {s.result}: {s.outputPath} size={s.totalSize / (1024f * 1024f):0.0} MB " +
                      $"errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime}");
            return s.result == BuildResult.Succeeded;
        }
    }
}
