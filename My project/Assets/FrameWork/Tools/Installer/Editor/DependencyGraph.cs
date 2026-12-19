using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FrameWork.Installer
{
    // Static framework scope. Edges point from consumer to dependency.
    public sealed class DependencyGraph
    {
        [Serializable]
        public sealed class Definition
        {
            public string name, reference;
            public string[] references, optionalUnityReferences, includePlatforms;
        }

        readonly SortedDictionary<string, Definition> nodes = new SortedDictionary<string, Definition>(StringComparer.Ordinal);
        readonly Dictionary<string,string> owners = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,string> guids = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        readonly string root;

        public DependencyGraph(string directory) => root = Path.GetFullPath(directory).Replace('\\','/').TrimEnd('/') + "/";

        public void Add(string path, Definition data, string guid)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(path)).Replace('\\','/');
            if (path.EndsWith(".asmref", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(data.reference)) throw new InvalidDataException(path);
                owners.Add(folder, data.reference);
                return;
            }
            if (string.IsNullOrEmpty(data.name)) throw new InvalidDataException(path);
            nodes.Add(data.name, data);
            owners.Add(folder, data.name);
            if (!string.IsNullOrEmpty(guid)) guids.Add("GUID:" + guid, data.name);
        }

        string Resolve(string name) => guids.TryGetValue(name, out var target) ? target : name;

        public string Owner(string input)
        {
            if (nodes.ContainsKey(input)) return input;
            string file = Path.GetFullPath(input.Replace('\\','/')).Replace('\\','/');
            if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return null;
            if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) file = file.Substring(0, file.Length - 5);
            if (!new[] { ".cs", ".asmdef", ".asmref" }.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) return null;
            for (int i = file.LastIndexOf('/'); i >= root.Length - 1; i = file.LastIndexOf('/', i - 1))
                if (owners.TryGetValue(file.Substring(0, i), out var id)) return Resolve(id);
            return null;
        }

        IEnumerable<string> Dependencies(string name) =>
            (nodes[name].references ?? Array.Empty<string>()).Select(Resolve).Distinct().OrderBy(x => x, StringComparer.Ordinal);

        public string Report(params string[] inputs)
        {
            var lines = new List<string> { "Framework assembly graph (" + nodes.Count + ") | static, all platforms" };
            var queue = new Queue<string>();
            var paths = new Dictionary<string,string>();
            foreach (string input in inputs.Distinct().OrderBy(x => x, StringComparer.Ordinal))
            {
                string id = Owner(input);
                if (id == null || !nodes.ContainsKey(id)) { lines.Add("Unmapped: " + input); continue; }
                lines.Add("Source: " + input + " = " + id);
                if (paths.ContainsKey(id)) continue;
                queue.Enqueue(id);
                paths.Add(id, id);
            }
            var consumers = nodes.Keys.SelectMany(id => Dependencies(id), (id, dep) => new { id, dep })
                .ToLookup(edge => edge.dep, edge => edge.id);
            foreach (var dep in consumers.Where(g => !nodes.ContainsKey(g.Key)))
                if (dep.Key.StartsWith("FrameWork", StringComparison.Ordinal) || dep.Key.StartsWith("GUID:", StringComparison.Ordinal))
                    lines.Add("Unresolved: " + dep.Key + " <- " + string.Join(", ", dep));
            if (inputs.Length == 0)
                foreach (string id in nodes.Keys) lines.Add(id + " -> " + string.Join(", ", Dependencies(id)));
            int roots = queue.Count;
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                var data = nodes[id];
                if (paths[id] == id) lines.Add("Requires: " + id + " -> " + string.Join(", ", Dependencies(id)));
                else lines.Add("Impact: " + paths[id]);
                if ((data.optionalUnityReferences ?? Array.Empty<string>()).Contains("TestAssemblies"))
                    lines.Add(((data.includePlatforms ?? Array.Empty<string>()).SequenceEqual(new[] { "Editor" })
                        ? "EditMode: " : "PlayMode: ") + id);
                foreach (var next in consumers[id])
                {
                    if (paths.ContainsKey(next)) continue;
                    paths.Add(next, paths[id] + " <- " + next);
                    queue.Enqueue(next);
                }
            }
            if (roots > 0) lines.Add("Affected consumers: " + (paths.Count - roots));
            return string.Join("\n", lines);
        }

#if UNITY_EDITOR
        public static DependencyGraph Scan()
        {
            var graph = new DependencyGraph(Hub.Root);
            foreach (string file in Directory.EnumerateFiles(Hub.Root, "*.asm*", SearchOption.AllDirectories))
            {
                if (!file.EndsWith(".asmdef") && !file.EndsWith(".asmref")) continue;
                graph.Add(file, UnityEngine.JsonUtility.FromJson<Definition>(File.ReadAllText(file)),
                    UnityEditor.AssetDatabase.AssetPathToGUID(file.Replace('\\','/')));
            }
            return graph;
        }
#endif
    }
}
