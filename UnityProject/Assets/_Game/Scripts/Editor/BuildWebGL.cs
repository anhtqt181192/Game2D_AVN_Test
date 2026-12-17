using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CuuCung.EditorTools
{
    /// <summary>
    /// Build bản web (WebGL) ra thư mục Builds/WebGL.
    /// - Menu "Cửu Cung/Build WebGL": chỉ build.
    /// - Menu "Cửu Cung/Build WebGL và chạy thử": build xong Unity tự mở trình duyệt qua server cục bộ.
    /// - Dòng lệnh: Unity.exe -batchmode -quit -projectPath . -executeMethod CuuCung.EditorTools.BuildWebGL.BuildFromCommandLine
    /// Lưu ý: không mở index.html bằng double-click (file://), WebGL cần chạy qua web server.
    /// </summary>
    public static class BuildWebGL
    {
        const string OutputDir = "Builds/WebGL";
        const string HomeScene = "Assets/_Game/Scenes/Home.unity";

        [MenuItem("Cửu Cung/Build WebGL")]
        public static void BuildOnly() => Build(false);

        [MenuItem("Cửu Cung/Build WebGL và chạy thử")]
        public static void BuildAndRun() => Build(true);

        public static void BuildFromCommandLine()
        {
            bool ok = Build(false);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool run)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                const string msg = "Máy chưa cài WebGL Build Support. Mở Unity Hub > Installs > (bản Unity) > Add modules > WebGL Build Support.";
                Debug.LogError("[Cửu Cung] " + msg);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Cửu Cung", msg, "OK");
                return false;
            }

            ProjectSetup.ApplySettings();
            PlayerSettings.defaultWebScreenWidth = 1344;
            PlayerSettings.defaultWebScreenHeight = 756;
            // Không nén để chạy được trên mọi web server tĩnh mà không cần cấu hình header
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;

            Directory.CreateDirectory(OutputDir);
            var options = new BuildPlayerOptions
            {
                scenes = ProjectSetup.GameScenes.Where(File.Exists).ToArray(),
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Cửu Cung] Build WebGL: {s.result}, {s.totalErrors} lỗi, {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime:mm\\:ss} → {Path.GetFullPath(OutputDir)}");
            return s.result == BuildResult.Succeeded;
        }
    }
}
