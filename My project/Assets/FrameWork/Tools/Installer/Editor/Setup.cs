using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static int Apply(params string[] names)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Open a regular scene in Edit Mode.");
            var all = Plan();
            var plan = all.Where(e => names.Contains(e.name)).ToArray();
            if (plan.Any(e => e.action == "Conflict" || e.action == "Missing") ||
                names.Except(plan.Select(e => e.name)).Any())
                throw new InvalidOperationException("Unresolved selection. Scan again.");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("FrameWork Setup");
            int count = 0;
            try
            {
                foreach (var e in plan.Where(e => e.action == "Create").OrderBy(e => e.path == null))
                {
                    if (!e.config && Components().Any(e.type.IsInstanceOfType)) continue;
                    if (e.path != null)
                    {
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(e.path);
                        foreach (var other in all.Where(o => !o.config))
                        {
                            int matches = prefab.GetComponentsInChildren(other.type, true).Length;
                            if (matches > 1 || (matches == 1 && Components().Any(other.type.IsInstanceOfType)))
                                throw new InvalidOperationException("Prefab conflict " + e.path + " / " + other.name);
                        }
                    }
                    const string label = "FrameWork Setup";
                    if (e.config)
                    {
                        const string folder = "Assets/FrameWork.Generated";
                        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "FrameWork.Generated");
                        string path = folder + "/" + e.name + ".asset";
                        if (System.IO.File.Exists(path) || System.IO.File.Exists(path + ".meta"))
                            throw new InvalidOperationException("Existing file " + path);
                        var asset = ScriptableObject.CreateInstance(e.type);
                        AssetDatabase.CreateAsset(asset, path);
                        Undo.RegisterCreatedObjectUndo(asset, label);
                    }
                    else
                    {
                        var go = e.path == null ? new GameObject(e.name) :
                            (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(e.path));
                        Undo.RegisterCreatedObjectUndo(go, label);
                        if (e.path == null)
                            Undo.AddComponent(go, e.name == "PoolManager" ? e.type.Assembly.GetType("FrameWork.MT_PoolManager") : e.type);
                        if (!go.GetComponent(e.type)) throw new InvalidOperationException(e.name);
                    }
                    count++;
                }
                Undo.CollapseUndoOperations(group);
                return count;
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
            finally { Undo.IncrementCurrentGroup(); }
        }

        [InitializeOnLoadMethod]
        static void FirstRun()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                string key = "FrameWork.Hub." + Application.dataPath;
                if (EditorPrefs.GetBool(key, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                EditorPrefs.SetBool(key, true);
                HubWindow.Open();
            };
        }
    }
}
