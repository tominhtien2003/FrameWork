using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Tests
{
    public sealed class RoadmapPhase6Tests
    {
        [TestCase("Foundation/Foundation Playground.unity")]
        [TestCase("SceneExample/Gameplay Playground.unity")]
        [TestCase("Features/Features Playground.unity")]
        [TestCase("Integrations/Integration Playground.unity")]
        public void PlaygroundLoadsWithAllScriptsIncludingInactiveObjects(string relativePath)
        {
            string path = "Assets/FrameWork/" + relativePath;
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), path);
            var previousActive = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            bool listed = scene.IsValid();
            bool alreadyLoaded = listed && scene.isLoaded;
            try
            {
                if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                Assert.IsTrue(scene.IsValid() && scene.isLoaded, path);
                Assert.Greater(scene.rootCount, 0, path);
                int scripts = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                        $"{path} / {child.name}");
                    scripts += child.GetComponents<MonoBehaviour>().Length;
                }
                Assert.Greater(scripts, 0, $"No behaviour found in {path}");
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded && SceneManager.GetActiveScene() != previousActive)
                    SceneManager.SetActiveScene(previousActive);
                if (!alreadyLoaded && scene.IsValid() && scene.isLoaded && scene.path == path)
                    Assert.IsTrue(EditorSceneManager.CloseScene(scene, !listed), path);
            }
        }

        [Test]
        public void RuntimeAssemblyDependenciesAreAcyclic()
        {
            var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.Player).ToDictionary(a => a.name);
            var complete = new HashSet<string>();
            var path = new List<string>();
            void Visit(Assembly assembly)
            {
                if (complete.Contains(assembly.name)) return;
                if (path.Contains(assembly.name))
                    Assert.Fail("Assembly cycle: " + string.Join(" -> ", path) + " -> " + assembly.name);
                path.Add(assembly.name);
                foreach (var dependency in assembly.assemblyReferences) Visit(dependency);
                path.RemoveAt(path.Count - 1);
                complete.Add(assembly.name);
            }

            foreach (string name in new[] { "FrameWork.Core", "FrameWork.Foundation", "FrameWork",
                         "FrameWork.Features", "FrameWork.Integrations" })
            {
                Assert.IsTrue(assemblies.TryGetValue(name, out var assembly), "Missing runtime assembly " + name);
                Visit(assembly);
            }
        }
    }
}
