using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace FrameWork.Installer
{
    public static class ContextBuilder
    {
        static readonly (string pattern, string label)[] Routes =
        {
            ("save|migration|mất dữ liệu|profile", "Save"),
            ("shop|reward|phần thưởng|iap|wallet|purchase", "Shop"),
            ("bug|lỗi|fix", "Sửa lỗi"),
            ("cpu|ram|gc|performance|tối ưu", "Tối ưu"),
            ("balance|progression|cân bằng|mô phỏng", "Cân bằng"),
            ("ui|ux|giao diện", "Giao diện"),
            ("vfx|audio|animation|âm thanh|hiệu ứng", "Hiệu ứng"),
            ("asset|shader|texture", "Asset"),
            ("build|release|phát hành", "Build"),
            ("bàn giao|memory|bộ nhớ project", "Bàn giao"),
            ("review|rà soát", "Review"),
            ("refactor", "Refactor"),
            ("module", "Module"),
            ("api|tài liệu|cấu hình", "Hỏi API")
        };

        static string Route(string task)
        {
            string label = Routes.FirstOrDefault(r => Regex.IsMatch(task, @"\b(" + r.pattern + @")\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).label ?? "Tính năng gameplay";
            string matrix = Hub.MergeDelegation("", Hub.AgentNames);
            var line = matrix.Split('\n').FirstOrDefault(x => x.StartsWith("| " + label, StringComparison.Ordinal));
            return line == null ? "Lead" : line.Split('|')[2].Trim();
        }

        static IEnumerable<Type> PublicTypes(Assembly assembly)
        {
            try { return assembly.GetExportedTypes(); }
            catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null && t.IsVisible); }
        }

        public static string Build(string task) => Build(task, Array.Empty<string>());

        public static string Build(string task, string[] changedPaths)
        {
            if (string.IsNullOrWhiteSpace(task)) throw new ArgumentException(nameof(task));
            var changed = new SortedSet<string>((changedPaths ?? Array.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Replace('\\','/')), StringComparer.Ordinal);
            var terms = Regex.Split(task, @"[^\p{L}\p{N}]+").Where(t => t.Length > 1).Distinct().ToArray();
            int Score(string text) => terms.Count(t => text.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
            var result = new StringBuilder("# ").AppendLine(task.Replace('\r',' ').Replace('\n',' '));
            result.AppendLine("## Task Planner").AppendLine(Route(task));
            void Section(string title, IEnumerable<string> lines, int limit)
            {
                result.Append("## ").AppendLine(title);
                var ordered = lines.Distinct().OrderByDescending(Score).ThenBy(x => x, StringComparer.Ordinal).ToArray();
                foreach (string line in ordered.Take(limit)) result.Append("- ").AppendLine(line);
                if (ordered.Length > limit) result.AppendLine($"Còn {ordered.Length - limit} mục ngoài phạm vi hiển thị.");
            }
            var types = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic &&
                (a.GetName().Name == "FrameWork" || a.GetName().Name.StartsWith("FrameWork.", StringComparison.Ordinal))
                && !a.GetName().Name.Contains("Tests")).SelectMany(PublicTypes);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;
            Section("API Catalog", types.SelectMany(t => t.GetMembers(flags)
                .Where(m => m is PropertyInfo || m is ConstructorInfo || m is EventInfo || (m is MethodInfo method && !method.IsSpecialName))
                .Select(m => t.FullName + " · " + m)), 100);

            var root = Hub.Root + "/";
            var paths = AssetDatabase.GetAllAssetPaths().Where(x => x.StartsWith("Assets/", StringComparison.Ordinal) ||
                x.StartsWith(root, StringComparison.Ordinal)).ToArray();
            Section("Prefab Catalog", paths.Where(x => x.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)), 50);
            Section("Feature Registry", paths.Where(x => x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
                (x.Contains("/Features/") || x.StartsWith("Assets/0_Game/", StringComparison.Ordinal)) &&
                !x.Contains("/Tests/") && !x.Contains("/Editor/")), 80);

            result.AppendLine("## Change Impact");
            foreach (var item in changed) result.Append("- ").AppendLine(item);
            if (changed.Count > 0)
                Section("Asset phụ thuộc", paths.Where(x => !changed.Contains(x) &&
                    Regex.IsMatch(x, @"\.(prefab|unity|asset|mat|controller)$", RegexOptions.IgnoreCase) &&
                    AssetDatabase.GetDependencies(x, true).Any(changed.Contains)), 100);
            result.AppendLine("Chỉ xét phụ thuộc asset đã import. Kiểm tra thêm mã C# và liên kết động.");
            return result.ToString();
        }
    }
}
