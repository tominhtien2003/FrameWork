using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        [Serializable] public class Snapshot
        {
            public string unity, platform, pipeline, input, defines;
            public string[] packages, assemblies, scenes, prefabs, configs, plugins, objects;
            public bool agents, ai;
        }

        public static Snapshot Scan() => Scan(Components());

        static Snapshot Scan(IEnumerable<Component> components)
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            var root = Root + "/";
            var paths = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") ||
                p.StartsWith(root)).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            string[] Files(string ext) => paths.Where(p => p.EndsWith(ext, StringComparison.OrdinalIgnoreCase)).ToArray();
            return new Snapshot
            {
                unity = Application.unityVersion, platform = target.ToString(),
                pipeline = pipeline ? pipeline.GetType().FullName : "Built-in",
                defines = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target))),
#if ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
                input = "Both",
#elif ENABLE_INPUT_SYSTEM
                input = "Input System",
#elif ENABLE_LEGACY_INPUT_MANAGER
                input = "Legacy",
#else
                input = "None",
#endif
                packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                    .Select(p => p.name + "@" + p.version).OrderBy(p => p).ToArray(),
                assemblies = UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Select(a => a.name).OrderBy(n => n).ToArray(),
                scenes = Files(".unity"), plugins = Files(".dll"), configs = Files(".asset"), prefabs = Files(".prefab"),
                objects = components.Select(c => c.gameObject.scene.path + "/" + c.name + " " + c.GetType().FullName).ToArray(),
                agents = System.IO.File.Exists("AGENTS.md"), ai = System.IO.Directory.Exists(".ai")
            };
        }

        public static IEnumerable<Component> Components()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene)) continue;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<Component>(true))
                    if (c) yield return c;
            }
        }

        [MenuItem("Tools/FrameWork/Project Scanner")]
        static void Report() => Debug.Log(JsonUtility.ToJson(Scan(), true));
    }
}
