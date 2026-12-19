using System;
using System.Collections.Generic;
using System.IO;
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
            ("save|migration|mất dữ liệu|lưu game|lưu dữ liệu|profile", "Save"),
            ("shop|reward|thưởng|iap|wallet|purchase|thanh toán|giao dịch|cửa hàng|quảng cáo|nhận quà|phát quà|mua gói|ví tiền", "Shop"),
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

        static string Route(string task, string level)
        {
            if (level == "Quick") return "Lead";
            string label = Routes.FirstOrDefault(r => Regex.IsMatch(task, @"\b(" + r.pattern + @")\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).label ?? "Tính năng gameplay";
            var available = Directory.Exists(".codex/agents")
                ? Hub.AgentNames.Where(id => File.Exists(".codex/agents/" + Hub.AgentFile(id))).ToArray()
                : Hub.AgentNames;
            if (available.Length == 0) return "Lead";
            string matrix = Hub.MergeDelegation("", available);
            var line = matrix.Split('\n').FirstOrDefault(x => x.StartsWith("| " + label, StringComparison.Ordinal));
            var roles = (line == null ? "Lead" : line.Split('|')[2].Trim()).Split('→').Select(x => x.Trim());
            if (level == "Production")
                roles = roles.Concat(new[] { "framework_reviewer", "qa_engineer" }.Where(available.Contains));
            return string.Join(" → ", roles.Distinct());
        }

        static IEnumerable<Type> PublicTypes(Assembly assembly)
        {
            try { return assembly.GetExportedTypes(); }
            catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null && t.IsVisible); }
        }

        public static string Build(string task) => Build(task, Array.Empty<string>());

        public static string Build(string task, string[] changedPaths) => Build(task, changedPaths, "");

        public static string Build(string task, string[] changedPaths, string criteria)
        {
            if (string.IsNullOrWhiteSpace(task)) throw new ArgumentException(nameof(task));
            var changed = new SortedSet<string>((changedPaths ?? Array.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Replace('\\','/')), StringComparer.Ordinal);
            var terms = Regex.Split(task, @"[^\p{L}\p{N}]+").Where(t => t.Length >= 3 || t == "UI" || t == "GC").Distinct().ToArray();
            int Score(string text) => terms.Count(t => text.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
            var result = new StringBuilder("# ").AppendLine(task.Replace('\r',' ').Replace('\n',' '));
            string scope = task + " " + criteria;
            string level = ProductionWorkflow.Select(scope, changed.ToArray());
            result.AppendLine("## Task Planner").AppendLine(Route(scope, level));
            if (!string.IsNullOrWhiteSpace(criteria)) result.AppendLine(criteria.Trim());
            result.AppendLine("## Quality Gate").AppendLine(ProductionWorkflow.Report(level));
            void Section(string title, IEnumerable<string> lines, int limit, bool filter = true)
            {
                result.Append("## ").AppendLine(title);
                var ordered = lines.Distinct().Where(x => !filter || Score(x) > 0).OrderByDescending(Score).ThenBy(x => x, StringComparer.Ordinal).ToArray();
                foreach (string line in ordered.Take(limit)) result.Append("- ").AppendLine(line);
                if (ordered.Length > limit) result.AppendLine($"Còn {ordered.Length - limit} mục ngoài phạm vi hiển thị.");
            }
            result.AppendLine("## Knowledge Base");
            foreach (string page in FrameworkKnowledge.Find(KnowledgeUpdater.Output, scope).Take(level == "Quick" ? 1 : 4))
                result.AppendLine("- " + KnowledgeUpdater.Output + "/" + page);
            if (level == "Quick") return result.ToString();
            var types = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic &&
                (a.GetName().Name == "FrameWork" || a.GetName().Name.StartsWith("FrameWork.", StringComparison.Ordinal))
                && !a.GetName().Name.Contains("Tests")).SelectMany(PublicTypes);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;
            Section("API Catalog", types.SelectMany(t => t.GetMembers(flags)
                .Where(m => m is PropertyInfo || m is ConstructorInfo || m is EventInfo || (m is MethodInfo method && !method.IsSpecialName))
                .Select(m => t.FullName + " · " + m)), 12);

            var root = Hub.Root + "/";
            var paths = AssetDatabase.GetAllAssetPaths().Where(x => x.StartsWith("Assets/", StringComparison.Ordinal) ||
                x.StartsWith(root, StringComparison.Ordinal)).ToArray();
            Section("Prefab Catalog", paths.Where(x => x.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)), 6);
            Section("Feature Registry", paths.Where(x => x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
                (x.Contains("/Features/") || x.StartsWith("Assets/0_Game/", StringComparison.Ordinal)) &&
                !x.Contains("/Tests/") && !x.Contains("/Editor/")), 8);

            result.AppendLine("## Change Impact");
            if (changed.Count > 0) result.AppendLine(DependencyGraph.Scan().Report(changed.ToArray()));
            foreach (var item in changed) result.Append("- ").AppendLine(item);
            if (changed.Count > 0)
                Section("Asset phụ thuộc", paths.Where(x => !changed.Contains(x) &&
                    Regex.IsMatch(x, @"\.(prefab|unity|asset|mat|controller)$", RegexOptions.IgnoreCase) &&
                    AssetDatabase.GetDependencies(x, true).Any(changed.Contains)), 100, false);
            result.AppendLine("Chỉ xét phụ thuộc asset đã import. Kiểm tra thêm mã C# và liên kết động.");
            return result.ToString();
        }
    }
}
