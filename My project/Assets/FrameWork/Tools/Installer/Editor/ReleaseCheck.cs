using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class ReleaseCheck : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;
        const string Report = "Library/FrameWorkRelease.txt";

        public static string[] Inspect(bool android, bool il2cpp, bool arm64, string[] scenes,
            string[] dependencies, Func<string, bool> exists)
        {
            var warnings = new List<string>();
            if (android && !il2cpp) warnings.Add("Android cần IL2CPP.");
            if (android && !arm64) warnings.Add("Android thiếu ARM64.");
            if (scenes.Length == 0) warnings.Add("Chưa bật scene nào trong Build Settings.");
            foreach (var scene in scenes)
                if (string.IsNullOrWhiteSpace(scene) || !exists(scene)) warnings.Add("Thiếu scene " + scene);
            if (dependencies.Any(path => path.EndsWith("/IntegrationPlayground.cs", StringComparison.OrdinalIgnoreCase)
                || path.IndexOf("FakeProvider", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("MockProvider", StringComparison.OrdinalIgnoreCase) >= 0))
                warnings.Add("Có thể còn mock SDK trong scene. Kiểm tra provider Ads và IAP.");
            return warnings.ToArray();
        }

        static string[] Dependencies(string[] scenes) =>
            AssetDatabase.GetDependencies(scenes.Where(File.Exists).ToArray(), true)
                .Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToArray();

        static IEnumerable<string> Sizes(string[] paths)
        {
            yield return "Dung lượng file nguồn theo byte (khác dung lượng sau đóng gói)";
            foreach (string path in paths)
                yield return (File.Exists(path) ? new FileInfo(path).Length.ToString() : "N/A") + "\t" + path;
        }

        [MenuItem("Tools/FrameWork/Release Check")]
        public static void Run()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var paths = Dependencies(scenes);
            bool android = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
            var warnings = Inspect(android, !android || PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)
                == ScriptingImplementation.IL2CPP, !android ||
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, scenes, paths, File.Exists)
                .Concat(GameConfigValidator.ValidateFiles(Directory.GetFiles("Assets", "*", SearchOption.AllDirectories)))
                .ToList();
            if (EditorUserBuildSettings.development) warnings.Add("Development Build đang bật.");
            File.WriteAllLines(Report, new[] { Application.unityVersion + " / " + EditorUserBuildSettings.activeBuildTarget }
                .Concat(warnings).Concat(Sizes(paths)));
            EditorUtility.DisplayDialog("Release Check", warnings.Count + " cảnh báo\n" +
                string.Join("\n", warnings.Take(10)) + "\n" + Report, "OK");
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            try
            {
                var summary = report.summary;
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                File.WriteAllLines("Library/FrameWorkBuild.txt", new[] {
                    summary.platform + " / " + summary.outputPath,
                    File.Exists(summary.outputPath)
                        ? "Dung lượng tệp đóng gói " + new FileInfo(summary.outputPath).Length + " bytes"
                        : "Chưa có kích thước tệp đóng gói tại thời điểm ghi báo cáo",
                    "Tệp đầu ra theo byte" }.Concat(report.GetFiles().Select(file => file.size + "\t" + file.path))
                    .Concat(new[] { "Ước tính từ scene bật trong Build Settings, có thể khác build bằng script" })
                    .Concat(Sizes(Dependencies(scenes))));
            }
            catch (Exception e) { Debug.LogWarning("FrameWork build report: " + e.Message); }
        }
    }
}
