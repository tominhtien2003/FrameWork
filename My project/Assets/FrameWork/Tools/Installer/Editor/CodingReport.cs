using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static string FormatReport(int count, Finding[] issues)
        {
            return "Assets/0_Game • Scripts " + count + " • Findings " + issues.Length + "\n" +
                string.Join("\n",issues.Select(f => $"{f.path}:{f.line} [{f.severity}] {f.id} {f.message}"));
        }
    }

    internal sealed partial class CodingPanel
    {
        int count;
        Hub.Finding[] results;
        string filter = "";
        partial void Extras(Hub.CodingConfig p)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Code Validator • Assets/0_Game",EditorStyles.boldLabel);
            if (GUILayout.Button("Scan / Refresh")) Try(() =>
            {
                results = null;
                var paths = AssetDatabase.GetAllAssetPaths().Where(x => x.StartsWith("Assets/0_Game/") && x.EndsWith(".cs")).ToArray();
                count = paths.Length;
                results = count == 0 ? Array.Empty<Hub.Finding>() : Hub.Analyze(p,paths,paths.Select(File.ReadAllText).ToArray());
            });
            if (results == null) return;
            EditorGUILayout.LabelField($"Scripts {count} • Findings {results.Length}");
            if (count == 0) EditorGUILayout.HelpBox("Không có script game trong Assets/0_Game.",MessageType.Warning);
            if (GUILayout.Button("Export Report")) Try(() =>
            {
                var path = EditorUtility.SaveFilePanel("Report","","CodingReport","txt");
                if (!string.IsNullOrEmpty(path)) File.WriteAllText(path,Hub.FormatReport(count,results));
            });
            filter = EditorGUILayout.TextField("Filter",filter);
            foreach (var issue in results)
            {
                string title = $"{issue.id}  {issue.path}:{issue.line}  {issue.message}";
                if (title.IndexOf(filter,StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (GUILayout.Button(new GUIContent(title,title),EditorStyles.linkLabel))
                    AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<MonoScript>(issue.path),issue.line);
            }
        }
    }
}
