using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public sealed class AgentPlan
        {
            const string Folder = ".codex/agents/";
            const string Guide = "AGENTS.md";
            const string Index = "ProjectSettings/FrameWorkAgents.txt";
            readonly string root;
            readonly string[] ids;
            readonly bool auto;
            readonly Dictionary<string,string> before = new Dictionary<string,string>();
            readonly Dictionary<string,string> writes = new Dictionary<string,string>();
            readonly List<string> actions = new List<string>();
            public string[] Actions => actions.ToArray();
            public int Changes => writes.Count;
            public string Preview => string.Join("\n",actions) + "\n" +
                string.Join("\n",writes.Where(x => x.Key != Index).Select(x => "\n" + x.Key + "\n" + x.Value));

            static string Hash(string value)
            {
                using var sha = SHA256.Create();
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value.Replace("\r\n","\n")))).Replace("-","");
            }

            // Framework Hub 1.2 shipped this exact reviewer wording in the repo.
            const string OriginalReviewerHash = "B797ABEB15EC362A33557639D778FABEB7E3738538528D313AA285D00C6D84A3";

            static bool IsOriginalAgent(string id, string existing, string template)
            {
                if (existing == null) return false;
                switch (id)
                {
                    case "framework_architect":
                    case "performance_engineer":
                    case "qa_engineer":
                        return Hash(existing) == Hash(template.TrimEnd('\n'));
                    case "framework_reviewer":
                        return Hash(existing) == OriginalReviewerHash;
                    default: return false;
                }
            }

            static string ReadRoleName(string text)
            {
                var match = Regex.Match(text, @"(?m)^[ \t]*(?:name|""name""|'name')\s*=\s*[""']([^""'\r\n]+)[""']");
                return match.Success ? match.Groups[1].Value : null;
            }

            string Safe(string relative)
            {
                string current = root;
                foreach (string part in relative.Split('/'))
                {
                    if (part == "." || part == ".." || part.Contains("\\") || part.Contains(":"))
                        throw new InvalidOperationException("Invalid path");
                    current = Path.Combine(current,part);
                    try
                    {
                        if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                            throw new InvalidOperationException("Linked path " + relative);
                    }
                    catch (FileNotFoundException) { }
                    catch (DirectoryNotFoundException) { }
                }
                return current;
            }

            string ReadFile(string key)
            {
                var path = Safe(key);
                if (Directory.Exists(path)) throw new InvalidOperationException("Expected file " + path);
                string value = File.Exists(path) ? File.ReadAllText(path) : null;
                before[key] = value;
                return value;
            }

            void Stage(string path,string text)
            {
                var old = before[path];
                if (old == text) return;
                writes.Add(path,text);
                actions.Add((old == null ? "Install  " : "Update  ") + path);
            }

            internal AgentPlan(string project, string[] selected, bool delegation)
            {
                root = Path.GetFullPath(project);
                if (!Directory.Exists(Safe("Assets")) || !Directory.Exists(Safe("ProjectSettings")))
                    throw new InvalidOperationException("Expected Unity project root.");
                auto = delegation;
                var catalog = AgentCatalog();
                ids = AgentNames.Where(selected.Contains).ToArray();
                if (ids.Length == 0 || selected.Except(ids).Any()) throw new ArgumentException("Select valid agents.");
                var hashes = new Dictionary<string,string>();
                foreach (string row in (ReadFile(Index) ?? "").Split('\n'))
                {
                    if (string.IsNullOrWhiteSpace(row)) continue;
                    var parts = row.Trim().Split(' ');
                    if (parts.Length != 2 || !catalog.ContainsKey(parts[0]) || hashes.ContainsKey(parts[0]) ||
                        !Regex.IsMatch(parts[1], "^[A-F0-9]{64}$")) throw new InvalidOperationException("Invalid agent index.");
                    hashes.Add(parts[0],parts[1]);
                }
                // Presets pick what to install or update; they do not uninstall roles.
                var routed = new HashSet<string>(ids);
                foreach (string known in AgentNames.Where(hashes.ContainsKey))
                {
                    if (ids.Contains(known)) continue;
                    var installed = ReadFile(Folder + AgentFile(known));
                    if (installed != null && ReadRoleName(installed) == known) routed.Add(known);
                }
                var folder = Safe(".codex/agents");
                if (Directory.Exists(folder))
                {
                    foreach (string path in Directory.GetFiles(folder,"*.toml"))
                    {
                        string file = Path.GetFileName(path);
                        var text = ReadFile(Folder + file);
                        var role = ReadRoleName(text);
                        if (role != null && routed.Contains(role) && AgentFile(role) != file)
                            throw new InvalidOperationException("Duplicate role " + role + " in " + file);
                    }
                }
                foreach (var id in ids)
                {
                    var path = Folder + AgentFile(id);
                    string old = ReadFile(path), body = catalog[id];
                    if (old != null && Hash(old) == Hash(body)) actions.Add("Reuse  " + path);
                    else if (IsOriginalAgent(id,old,body))
                    {
                        // Preserve the original bytes and wording; this is not a template update.
                        actions.Add("Reuse original  " + path);
                        hashes[id] = Hash(old);
                        continue;
                    }
                    else
                    {
                        if (old != null && (!hashes.TryGetValue(id,out string saved) || Hash(old) != saved))
                            throw new InvalidOperationException("Local changes or unmanaged file " + path);
                        Stage(path,body);
                    }
                    hashes[id] = Hash(body);
                }
                if (auto) Stage(Guide, MergeDelegation(ReadFile(Guide) ?? "",AgentNames.Where(routed.Contains).ToArray()));
                else actions.Add("Keep AGENTS.md unchanged");
                Stage(Index,string.Join("\n",AgentNames.Where(hashes.ContainsKey).Select(id => id + " " + hashes[id])) + "\n");
            }

            public void Apply()
            {
                var check = new AgentPlan(root,ids,auto);
                if (before.Count != check.before.Count || before.Any(x => !check.before.TryGetValue(x.Key,out var v) || v != x.Value)
                    || Preview != check.Preview) throw new InvalidOperationException("Files changed. Preview again.");
                string backup = ".ai/AgentBackup-" + Guid.NewGuid().ToString("N") + "/";
                var done = new Stack<string>();
                try
                {
                    foreach (var pair in writes)
                    {
                        string path = Safe(pair.Key);
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                        try
                        {
                            File.WriteAllText(temp,pair.Value,new UTF8Encoding(false));
                            if (before[pair.Key] == null) File.Move(temp,path);
                            else
                            {
                                string copy = Safe(backup + pair.Key);
                                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                                CheckUnchanged(before[pair.Key],File.ReadAllText(path));
                                File.Replace(temp,path,copy);
                            }
                            done.Push(pair.Key);
                        }
                        finally { if (File.Exists(temp)) File.Delete(temp); }
                    }
                }
                catch
                {
                    foreach (var key in done)
                    {
                        string path = Safe(key);
                        if (!File.Exists(path) || File.ReadAllText(path) != writes[key]) continue;
                        if (before[key] == null) File.Delete(path);
                        else File.Copy(Safe(backup + key),path,true);
                    }
                    throw;
                }
            }
        }

        public static AgentPlan PreviewAgents(string root,string[] selected,bool auto = true)
            => new AgentPlan(root,selected,auto);
    }
}
