using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace FrameWork.Installer
{
    // No Unity dependency. The same scanner runs in the Editor and from PowerShell.
    public static class FrameworkKnowledge
    {
        const string Marker = "<!-- FrameWork Knowledge v1 ";
        static readonly Regex Declaration = new Regex(
            @"^\s*public\s+(?:(?:static|sealed|abstract|partial|readonly|virtual|override|async|new|unsafe|extern)\s+)*(?:(?:class|struct|interface|enum|record)\s+(\w+)|(?:[\w.<>,?\[\] ]+\s+)?(\w+)(?:<[^>]+>)?\s*\()",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        static readonly Regex Words = new Regex(@"[\p{L}\p{N}_]+");
        static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        static string Id(string path)
        {
            var parts = path.Split('/');
            if (parts.Length == 1) return "_Root";
            if (parts.Length > 2 && (parts[0] == "Tools" || parts[0] == "UI" ||
                (parts[0] == "Movement" && parts[1] == "Waypoints")))
                return parts[0] + "." + parts[1];
            return parts[0];
        }

        static IEnumerable<string> Files(string dir)
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(dir))
            {
                var attr = File.GetAttributes(path);
                if ((attr & FileAttributes.ReparsePoint) != 0 || Path.GetFileName(path).StartsWith(".")) continue;
                if ((attr & FileAttributes.Directory) != 0)
                {
                    foreach (string file in Files(path)) yield return file;
                }
                else if (!path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) yield return path;
            }
        }

        static string Wrap(string body) => Marker + Hash(Encoding.UTF8.GetBytes(body)) + " -->\n" + body;

        public static bool Owned(string content)
        {
            if (!content.StartsWith(Marker, StringComparison.Ordinal)) return false;
            int pos = content.IndexOf('\n');
            return pos > 0 && content == Wrap(content.Substring(pos + 1));
        }

        static void Publish(string dir, Dictionary<string,string> pages)
        {
            Directory.CreateDirectory(dir);
            var obsolete = new List<string>();
            foreach (var file in Directory.GetFiles(dir, "*.md"))
            {
                string name = Path.GetFileName(file);
                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                {
                    if (pages.ContainsKey(name)) throw new IOException("Linked page: " + file);
                    continue;
                }
                string current = File.ReadAllText(file).Replace("\r\n", "\n");
                if (!pages.TryGetValue(name, out var next))
                {
                    if (Owned(current)) obsolete.Add(file);
                }
                else if (current == next) pages.Remove(name);
                else if (!Owned(current)) throw new IOException("Preserving local notes: " + file);
            }
            foreach (var page in pages.OrderBy(p => p.Key == "INDEX.md"))
            {
                string file = Path.Combine(dir, page.Key);
                string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(tmp, page.Value, new UTF8Encoding(false));
                    if (File.Exists(file)) File.Replace(tmp, file, null);
                    else File.Move(tmp, file);
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            foreach (string file in obsolete) File.Delete(file);
        }

        public static void Build(string sourceRoot, string outputDir)
        {
            string root = Path.GetFullPath(sourceRoot).TrimEnd('/', '\\');
            var hints = new Dictionary<string,string[]>(StringComparer.Ordinal);
            string guide = Path.Combine(root, "Tools/Installer/Editor/KnowledgeHints.txt");
            if (File.Exists(guide))
                foreach (var line in File.ReadAllLines(guide).Where(l => !string.IsNullOrWhiteSpace(l)))
                {
                    var fields = line.Split('|');
                    if (fields.Length != 3) throw new InvalidDataException("Invalid KnowledgeHints row: " + line);
                    hints.Add(fields[0], fields);
                }

            var pages = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var index = new StringBuilder("# FrameWork\n\n");
            var tests = new Dictionary<string,HashSet<string>>(StringComparer.Ordinal);
            var types = new Dictionary<string,HashSet<string>>(StringComparer.Ordinal);
            var cards = new Dictionary<string,StringBuilder>(StringComparer.Ordinal);
            foreach (string file in Files(root).OrderBy(x => x, StringComparer.Ordinal))
            {
                string path = file.Substring(root.Length + 1).Replace('\\','/');
                string id = Id(path);
                if (!cards.TryGetValue(id, out var card))
                {
                    card = new StringBuilder("# ").Append(id).Append("\n\n");
                    if (hints.TryGetValue(id, out var hint)) card.Append(hint[2]).Append("\n\n");
                    cards.Add(id, card);
                    types.Add(id, new HashSet<string>(StringComparer.Ordinal));
                }
                if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    card.Append("- ").Append(path);
                    if (Regex.IsMatch(path, @"\.(mm|shader|asmdef|asmref|json|ps1)$", RegexOptions.IgnoreCase))
                        card.Append(" #").Append(Hash(Encoding.UTF8.GetBytes(File.ReadAllText(file).Replace("\r\n", "\n"))), 0, 12);
                    card.Append('\n');
                    continue;
                }
                string code = File.ReadAllText(file).Replace("\r\n", "\n");
                bool test = ("/" + path).Contains("/Tests/");
                if (test) tests[path] = new HashSet<string>(Words.Matches(code).Cast<Match>().Select(m => m.Value));
                card.Append("- ").Append(path).Append(" #").Append(Hash(Encoding.UTF8.GetBytes(code)), 0, 12);
                var names = new HashSet<string>();
                foreach (Match m in Declaration.Matches(code))
                {
                    string name = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                    if (m.Groups[1].Success && !test) types[id].Add(name);
                    if (!test && names.Add(name)) card.Append(' ').Append(name);
                }
                card.Append('\n');
            }
            foreach (string child in cards.Keys.Where(k => k.Contains(".")).ToArray())
            {
                string parent = child.Split('.')[0];
                if (!hints.TryGetValue(parent, out var guideRow)) continue;
                if (!cards.ContainsKey(parent))
                {
                    cards[parent] = new StringBuilder("# ").Append(parent).Append("\n\n")
                        .Append(guideRow[2]).Append("\n\n");
                    types[parent] = new HashSet<string>(StringComparer.Ordinal);
                }
                cards[parent].Append("- ").Append(child).Append(".md\n");
            }
            // Register an action only when its public type exists in this installation.
            var actions = new Dictionary<string,List<string>>();
            string registry = Path.Combine(root, "Tools/Installer/Editor/Capabilities.txt");
            if (File.Exists(registry))
            {
                foreach (var line in File.ReadLines(registry).Where(s => !string.IsNullOrWhiteSpace(s)))
                {
                    string[] fields = line.Split('|');
                    if (fields.Length != 3 || fields.Any(string.IsNullOrWhiteSpace))
                        throw new InvalidDataException("Invalid capability: " + line);
                    foreach (var pair in types.Where(t => t.Value.Contains(fields[0])))
                    {
                        if (!actions.TryGetValue(pair.Key, out var words))
                        {
                            words = new List<string>();
                            actions[pair.Key] = words;
                            cards[pair.Key].Append("\n## API contracts\n");
                        }
                        words.Add(fields[1]);
                        cards[pair.Key].Append("- @").Append(line).Append('\n');
                    }
                }
            }
            foreach (string id in cards.Keys.OrderBy(x => x, StringComparer.Ordinal))
            {
                string name = id + ".md";
                index.Append("- ").Append(name);
                index.Append(" | ");
                if (hints.TryGetValue(id, out var hint)) index.Append(hint[1]);
                if (actions.TryGetValue(id, out var phrases)) index.Append(",").Append(string.Join(",", phrases));
                index.Append(" |").Append(string.Join(",", types[id].OrderBy(t => t, StringComparer.Ordinal)));
                index.Append('\n');
                var related = tests.Where(pair => pair.Value.Overlaps(types[id])).Select(p => p.Key)
                    .OrderBy(p => p, StringComparer.Ordinal).ToArray();
                if (related.Length > 0)
                    cards[id].Append("\n## Test nhắc tên kiểu\n- ").Append(string.Join("\n- ", related)).Append('\n');
                pages.Add(name, Wrap(cards[id].ToString()));
            }
            pages.Add("INDEX.md", Wrap(index.ToString()));
            Publish(outputDir, pages);
        }

        static string Normalize(string s, bool fold)
        {
            string split = Regex.Replace(s, @"([a-z])([A-Z])", "$1 $2");
            if (!fold) return " " + Regex.Replace(split.ToLowerInvariant().Normalize(), @"[^\p{L}\p{N}]+", " ").Trim() + " ";
            string text = split.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            return " " + Regex.Replace(Regex.Replace(text, @"\p{Mn}", ""), @"[^a-z0-9]+", " ").Trim() + " ";
        }

        public static int Match(string task, string terms)
        {
            bool fold = task.All(c => c < 128);
            string query = Normalize(task, fold);
            string compact = Normalize(task.ToLowerInvariant(), fold);
            var hits = terms.Split(',').SelectMany(term => new[] { Normalize(term, fold), Normalize(term.ToLowerInvariant(), fold) }).Distinct()
                .Where(t => t.Length > 2 && (query.Contains(t) || compact.Contains(t))).OrderByDescending(t => t.Length).ToArray();
            if (hits.Length == 0) return 0;
            return hits[0].Length * 4 + Math.Min(12, hits.Count(t => !hits[0].Contains(t)) * 4);
        }

        public static string[] Find(string outputDir, string task)
        {
            string file = Path.Combine(outputDir, "INDEX.md");
            if (!File.Exists(file) || string.IsNullOrWhiteSpace(task)) return Array.Empty<string>();
            return File.ReadLines(file).Where(l => l.StartsWith("- ", StringComparison.Ordinal))
                .Select(l => l.Substring(2).Split('|'))
                .Where(p => p.Length == 3 && Path.GetFileName(p[0].Trim()) == p[0].Trim() &&
                    !p[0].Contains("\\") && p[0].Trim().EndsWith(".md", StringComparison.Ordinal))
                .Select(p => new { File = p[0].Trim(), Score = Match(task,
                    p[1] + "," + p[2] + "," + Path.GetFileNameWithoutExtension(p[0].Trim())) })
                .Where(m => m.Score > 0).OrderByDescending(m => m.Score).ThenBy(m => m.File, StringComparer.Ordinal)
                .Take(4).Select(m => m.File).ToArray();
        }
    }
}
