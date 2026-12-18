using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    [InitializeOnLoad]
    internal sealed class KnowledgeUpdater : AssetPostprocessor
    {
        internal const string Output = ".ai/Framework/Knowledge";

        static KnowledgeUpdater() => Schedule();

        static void Schedule()
        {
            EditorApplication.update -= Refresh;
            EditorApplication.update += Refresh;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] oldPaths)
        {
            string root = Hub.Root;
            if (imported.Concat(deleted).Concat(moved).Concat(oldPaths)
                .Any(p => p == root || p.StartsWith(root + "/", StringComparison.Ordinal)))
                Schedule();
        }

        [MenuItem("Tools/FrameWork/Rebuild Knowledge Base")]
        static void Refresh()
        {
            EditorApplication.update -= Refresh;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Schedule();
                return;
            }
            if (!Directory.Exists(Hub.Root)) return;
            try { FrameworkKnowledge.Build(Hub.Root, Output); }
            catch (Exception e) { Debug.LogWarning("FrameWork Knowledge: " + e.Message); }
        }
    }
}
