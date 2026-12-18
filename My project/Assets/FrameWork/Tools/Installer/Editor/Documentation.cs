using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        const string Start = "<!-- FRAMEWORK_RULES_START -->", End = "<!-- FRAMEWORK_RULES_END -->";
        public static string MergeRules(string original)
        {
            int a = original.IndexOf(Start, StringComparison.Ordinal), b = original.IndexOf(End, StringComparison.Ordinal);
            if ((a < 0) != (b < 0) || a > b || a != original.LastIndexOf(Start, StringComparison.Ordinal)
                || b != original.LastIndexOf(End, StringComparison.Ordinal)) throw new InvalidOperationException("Invalid AGENTS markers");
            var profile = CodingConfig.Load();
            string block = Start + "\nTra từ khóa trong .ai/Framework/Knowledge/INDEX.md và chỉ đọc trang module liên quan. Nếu thiếu, tra source. Đọc .ai/Framework/CodingRules/CODING_STANDARDS.md cùng quy tắc liên quan. "
                + (profile.reuse ? "Ưu tiên dùng lại module, prefab và service hiện có. " : "")
                + (profile.tests ? "Thêm test hồi quy. " : "") + "Giữ code game ngoài Framework.\n" + End;
            return a < 0 ? original + "\n" + block + "\n" : original.Substring(0,a) + block + original.Substring(b + End.Length);
        }

        public static Dictionary<string,string> Documents()
        {
            var scan = Scan();
            var catalog = Catalog();
            var installed = Installed();
            var groups = Read().groups.Where(g => installed.Contains(g.id)).ToArray();
            var api = new List<string>();
            foreach (var group in groups)
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == group.assembly);
                foreach (var t in assembly.GetExportedTypes().OrderBy(t => t.FullName))
                {
                    api.Add("## " + t.FullName);
                    foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName))
                        api.Add("- `" + m + "`");
                }
            }
            var docs = new Dictionary<string,string>
            {
                ["MODULE_CATALOG.md"] = string.Join("\n", groups.Select(g => "- " + g.id + " / " + g.assembly + " / " + string.Join(", ", g.folders))),
                ["API_REFERENCE.md"] = string.Join("\n", api),
                ["ASSET_CATALOG.md"] = string.Join("\n", catalog.Select(p => "- " + AssetDatabase.AssetPathToGUID(p) + " " + p)),
                ["SERVICE_REGISTRY.md"] = string.Join("\n", Plan().Select(e => "- " + e.name + " " + e.action + " " + e.path)),
                ["DEPENDENCIES.md"] = string.Join("\n",groups.Select(g => "- " + g.id + " cần " + string.Join(", ", g.requires.Concat(g.packages)))) + "\n" + string.Join("\n",Dependencies(scan)),
                ["REUSE_RULES.md"] = "Kiểm tra service của game, object tương thích, prefab game rồi prefab framework. Trùng tên cần xác minh type và assembly. Không dùng dữ liệu demo làm cấu hình thật.",
                ["LIMITATIONS.md"] = "Snapshot chỉ gồm object trong scene đã mở. Kiểm tra lại sau khi đổi scene. SDK thương mại cần provider thật.",
                ["PROJECT_SNAPSHOT.json"] = JsonUtility.ToJson(scan,true),
                ["INSTALLED_MODULES.json"] = JsonUtility.ToJson(new Manifest { version = Read().version, groups = groups },true)
            };
            AddRecipes(docs, installed);
            foreach (var rule in Rules(CodingConfig.Load())) docs.Add(rule.Key,rule.Value);
            docs["INDEX.md"] = "# FrameWork " + Read().version + "\n" + string.Join(", ", installed) + "\n" +
                string.Join("\n", docs.Keys.Select(k => "- [" + k + "](" + k + ")"));
            return docs;
        }

        static partial void AddRecipes(Dictionary<string,string> docs, string[] installed);

        public static void CheckUnchanged(string expected, string current)
        {
            if (expected != current) throw new InvalidOperationException("File changed after preview. Please retry.");
        }

        [MenuItem("Tools/FrameWork/AI Documentation")]
        internal static void Publish()
        {
            var docs = Documents();
            const string dir = ".ai/Framework", agents = "AGENTS.md", style = ".editorconfig";
            var config = CodingConfig.Load();
            string ReadLocal(string file) => System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : null;
            var previous = new Dictionary<string,string> { [style] = ReadLocal(style), [agents] = ReadLocal(agents) };
            docs[style] = MergeEditorConfig(previous[style] ?? "", config);
            docs[agents] = MergeRules(previous[agents] ?? "");
            if (!EditorUtility.DisplayDialog("Cập nhật tài liệu", dir + "\n" + string.Join("\n",docs.Keys) +
                "\nCập nhật AGENTS.md và .editorconfig ở gốc project. Sao lưu file hiện có.", "Áp dụng","Hủy")) return;
            foreach (var pair in previous) CheckUnchanged(pair.Value,ReadLocal(pair.Key));
            System.IO.Directory.CreateDirectory(dir);
            var backup = ".ai/FrameworkBackup-" + Guid.NewGuid().ToString("N");
            foreach (var pair in docs)
            {
                bool root = pair.Key == agents || pair.Key == style;
                string path = root ? pair.Key : dir + "/" + pair.Key;
                if (root) CheckUnchanged(previous[path],ReadLocal(path));
                if (!root) System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                if (System.IO.File.Exists(path))
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(backup + "/" + pair.Key));
                    System.IO.File.Copy(path,backup + "/" + pair.Key);
                }
                string tmp = path + "." + Guid.NewGuid().ToString("N");
                System.IO.File.WriteAllText(tmp,pair.Value);
                if (System.IO.File.Exists(path)) System.IO.File.Replace(tmp,path,null);
                else System.IO.File.Move(tmp,path);
            }
        }
    }
}
