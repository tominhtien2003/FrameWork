using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class GameConfigValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        static bool IsGeneratedConfig(string path)
        {
            if (!path.Replace('\\', '/').EndsWith("/Data/Config.table.csv", StringComparison.OrdinalIgnoreCase))
                return false;
            var root = Directory.GetParent(Path.GetFullPath(path))?.Parent;
            return root != null && File.Exists(Path.Combine(root.FullName, "Prefabs", "Root.prefab")) &&
                File.Exists(Path.Combine(root.FullName, "Runtime", "Game." + root.Name + ".asmdef"));
        }

        public static string[] ValidateFiles(IEnumerable<string> paths)
        {
            var issues = new List<string>();
            foreach (string path in paths)
            {
                bool csv = path.EndsWith(".table.csv", StringComparison.OrdinalIgnoreCase);
                if (!csv && !path.EndsWith(".table.json", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    string source = File.ReadAllText(path);
                    var table = csv ? GameTable.Parse(source) : JsonUtility.FromJson<GameTable>(source);
                    if (table == null) throw new InvalidDataException("Empty table");
                    var errors = table.Validate();
                    foreach (string issue in errors) issues.Add(path + " — " + issue);
                    if (errors.Length == 0 && csv && IsGeneratedConfig(path))
                    {
                        if (string.Join(",", table.columns) != "id,preset,num_level" || table.columns.Length != 3 ||
                            table.rows.Length != 1 || table.rows[0].cells[0] != "Start" ||
                            source.Trim().Split('\n').Length != 2)
                            issues.Add(path + " — Expected id,preset,num_level and one Start row.");
                        else if (Array.IndexOf(GameGenerator.Presets, table.rows[0].cells[1].Trim()) < 0)
                            issues.Add(path + " — Unknown game preset.");
                    }
                }
                catch (Exception e) { issues.Add(path + " — " + e.Message); }
            }
            return issues.ToArray();
        }

        static string[] Scan() => ValidateFiles(Directory.GetFiles("Assets", "*", SearchOption.AllDirectories));

        [MenuItem("Tools/FrameWork/Config Validator")]
        static void Show()
        {
            var errors = Scan();
            EditorUtility.DisplayDialog("Config Validator", errors.Length == 0 ?
                "Không phát hiện lỗi trong *.table.csv và *.table.json dưới Assets." : string.Join("\n", errors), "OK");
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            var errors = Scan();
            if (errors.Length > 0) throw new BuildFailedException(string.Join("\n", errors));
        }
    }
}
