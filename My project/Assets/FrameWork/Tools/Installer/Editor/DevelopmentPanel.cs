using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class DevelopmentPanel
    {
        const string PathName = ".ai/FRAMEWORK_CONTEXT.md";
        const string Begin = "<!-- FRAMEWORK_CONTEXT_START -->", End = "<!-- FRAMEWORK_CONTEXT_END -->";
        string task = "", name = "Feature", criteria = "", preview, original, report;
        Vector2 scroll;

        public static string Merge(string original, string context)
        {
            original ??= "";
            if (string.IsNullOrWhiteSpace(context) || context.Contains(Begin) || context.Contains(End))
                throw new ArgumentException(nameof(context));
            int start = original.IndexOf(Begin, StringComparison.Ordinal);
            int end = original.IndexOf(End, StringComparison.Ordinal);
            string block = Begin + "\n" + context.TrimEnd() + "\n" + End;
            if (start < 0 && end < 0)
                return original + (original.Length == 0 ? "" : "\n\n") + block + "\n";
            if (start < 0 || end <= start || start != original.LastIndexOf(Begin, StringComparison.Ordinal)
                || end != original.LastIndexOf(End, StringComparison.Ordinal))
                throw new InvalidOperationException("Marker FRAMEWORK_CONTEXT không hợp lệ.");
            return original.Substring(0, start) + block + original.Substring(end + End.Length);
        }

        public static string TestSource(string name, string criteria)
        {
            if (!Hub.CodingConfig.Identifier(name) || string.IsNullOrWhiteSpace(criteria))
                throw new ArgumentException("Tên hoặc tiêu chí không hợp lệ.");
            var source = new StringBuilder("using NUnit.Framework;\npublic sealed class " + name + "AcceptanceTests\n{\n");
            int i = 0;
            foreach (var line in criteria.Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                var escaped = line.Replace("\"", "\"\"");
                source.AppendLine($"    [Test] public void Case{++i}() => Assert.Inconclusive(@\"{escaped}\");");
            }
            return source.AppendLine("}").ToString();
        }

        void GenerateTests()
        {
            string code = TestSource(name, criteria);
            string root = "Assets/0_Game/Acceptance/" + name + "Tests";
            if (Directory.Exists(root) || File.Exists(root) || File.Exists(root + ".meta"))
                throw new IOException("Đích đã tồn tại " + root);
            Directory.CreateDirectory(root);
            string assembly = "Game.Acceptance." + name;
            File.WriteAllText(root + "/" + assembly + ".asmdef", "{\"name\":\"" + assembly +
                "\",\"includePlatforms\":[\"Editor\"],\"optionalUnityReferences\":[\"TestAssemblies\"]}");
            File.WriteAllText(root + "/" + name + "AcceptanceTests.cs", code);
            report = "Đã tạo " + root + ". Thêm tham chiếu assembly và thay Assert.Inconclusive bằng kiểm thử thực tế.";
            AssetDatabase.Refresh();
        }

        static string Read() => File.Exists(PathName) ? File.ReadAllText(PathName) : null;

        void Sync()
        {
            if (Read() != original) throw new IOException("File đã thay đổi, cần xem trước lại.");
            Directory.CreateDirectory(".ai");
            if (original == null)
            {
                using var writer = new StreamWriter(new FileStream(PathName, FileMode.CreateNew, FileAccess.Write));
                writer.Write(preview);
            }
            else
            {
                string temp = PathName + "." + Guid.NewGuid().ToString("N");
                File.WriteAllText(temp, preview);
                try { File.Replace(temp, PathName, temp + ".bak"); }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            report = "Đã lưu " + PathName;
            preview = null;
        }

        public void Draw()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try
            {
                GUILayout.Label("Nhiệm vụ và asset đã chọn trong Project");
                EditorGUI.BeginChangeCheck();
                task = EditorGUILayout.TextArea(task, GUILayout.MinHeight(42));
                GUILayout.Label("Mỗi dòng là một tiêu chí nghiệm thu");
                criteria = EditorGUILayout.TextArea(criteria, GUILayout.MinHeight(50));
                if (EditorGUI.EndChangeCheck()) preview = null;
                if (GUILayout.Button("Xem trước " + PathName))
                {
                    preview = null;
                    original = Read();
                    var paths = Selection.assetGUIDs.Select(guid => AssetDatabase.GUIDToAssetPath(guid)).ToArray();
                    preview = Merge(original, ContextBuilder.Build(task, paths, criteria));
                }
                if (preview != null)
                {
                    EditorGUILayout.TextArea(preview, GUILayout.ExpandHeight(true));
                    if (GUILayout.Button("Sao chép")) EditorGUIUtility.systemCopyBuffer = preview;
                    if (GUILayout.Button("Đồng bộ vùng FRAMEWORK_CONTEXT") &&
                        EditorUtility.DisplayDialog("Đồng bộ", "Thay nội dung giữa hai marker theo bản xem trước. Giữ bản sao file cũ.", "Ghi", "Hủy"))
                        Sync();
                }
                if (GUILayout.Button("Review Assets/0_Game"))
                {
                    var issues = Hub.ValidateGame(Hub.CodingConfig.Load());
                    report = issues.Length + " phát hiện\n" + string.Join("\n", issues.Select(x => $"{x.path}:{x.line} {x.id} {x.message}"));
                }
                name = EditorGUILayout.TextField("Tên tính năng", name);
                if (GUILayout.Button("Tạo khung test Edit Mode")) GenerateTests();
            }
            catch (Exception e) when (!(e is ExitGUIException)) { report = e.Message; }
            finally { EditorGUILayout.EndScrollView(); }
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.TextArea(report, GUILayout.MaxHeight(100));
        }
    }
}
