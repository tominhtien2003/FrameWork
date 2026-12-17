using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace FrameWork.Installer.Tests
{
    public sealed class HubTests
    {
        [Test]
        public void CompositePrefabProvidesBootstrapWithoutDuplicate()
        {
            string path = "Assets/HubProbe" + System.Guid.NewGuid().ToString("N") + ".prefab";
            var probe = new UnityEngine.GameObject("HubProbe");
            var audio = System.Type.GetType("FrameWork.AudioManager, FrameWork");
            var bootstrap = System.Type.GetType("FrameWork.GameBootstrap, FrameWork.Core");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                probe.AddComponent(audio);
                probe.AddComponent(bootstrap);
                PrefabUtility.SaveAsPrefabAsset(probe, path);
                UnityEngine.Object.DestroyImmediate(probe);
                Assert.AreEqual(1, Hub.Apply("GameBootstrap", "AudioManager"));
                Assert.AreEqual(0, Hub.Apply("GameBootstrap", "AudioManager"));
                Assert.AreEqual(1, Hub.Components().Count(bootstrap.IsInstanceOfType));
            }
            finally
            {
                if (probe) UnityEngine.Object.DestroyImmediate(probe);
                Undo.RevertAllDownToGroup(group);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void HealthIsReadOnlyAndRecognizesDuplicateListeners()
        {
            var a = new UnityEngine.GameObject("Probe A");
            var b = new UnityEngine.GameObject("Probe B");
            try
            {
                a.AddComponent<UnityEngine.AudioListener>().enabled = false;
                b.AddComponent<UnityEngine.AudioListener>().enabled = false;
                CollectionAssert.Contains(Hub.Health(), "Conflict AudioListener");
                Assert.IsTrue(a && b);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void RecipeIndexIncludesExistingExamples()
        {
            var recipes = Hub.Documents()["GAMEPLAY_RECIPES.md"];
            Assert.AreEqual(6, recipes.Split(new[] { "## " }, System.StringSplitOptions.None).Length - 1);
            StringAssert.Contains("RewardPlayground.cs", recipes);
            StringAssert.Contains("IntegrationPlayground.cs", recipes);
        }

        [Test]
        public void DocsOnlyReplaceManagedSection()
        {
            string text = Hub.MergeRules("local") + "suffix";
            Assert.AreEqual(text, Hub.MergeRules(text));
            Assert.IsTrue(text.StartsWith("local") && text.EndsWith("suffix"));
            Assert.Throws<System.InvalidOperationException>(() => Hub.MergeRules(text + text));
            var docs = Hub.Documents();
            StringAssert.Contains("GameBootstrap", docs["API_REFERENCE.md"]);
            StringAssert.Contains("AudioManager.prefab", docs["ASSET_CATALOG.md"]);
        }

        [Test]
        public void ApplyCreatesBootstrapOnlyOnceAndSupportsUndo()
        {
            var previous = SceneManager.GetActiveScene();
            var ownsScene = !string.IsNullOrEmpty(previous.path);
            var scene = ownsScene ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive) : previous;
            int CountBootstrap() => scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))
                .Count(component => component != null && component.GetType().FullName == "FrameWork.GameBootstrap");
            var original = CountBootstrap();
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            try
            {
                if (scene != SceneManager.GetActiveScene()) SceneManager.SetActiveScene(scene);
                Assert.AreEqual(scene, SceneManager.GetActiveScene());
                Assert.AreEqual(0, original, "Test requires a scene without a bootstrap.");
                Assert.AreEqual(1, Hub.Apply("GameBootstrap"));
                Assert.AreEqual(0, Hub.Apply("GameBootstrap"));
                Assert.AreEqual(original + 1, CountBootstrap());
                Undo.RevertAllDownToGroup(group);
                Assert.AreEqual(original, CountBootstrap());
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded && CountBootstrap() != original)
                    Undo.RevertAllDownToGroup(group);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (ownsScene && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase("AudioManager.prefab")]
        [TestCase("GameBootstrap.cs")]
        public void CatalogIncludesExistingAssetExactlyOnce(string file)
        {
            string[] paths = Hub.Catalog();
            var matches = paths.Where(path => path.EndsWith("/" + file)).ToArray();
            Assert.That(matches, Has.Length.EqualTo(1));
            Assert.That(AssetDatabase.AssetPathToGUID(matches[0]), Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void ResolveExpandsDependenciesOnceBeforeConsumers()
        {
            var list = Hub.Resolve("Integrations", "Core", "Integrations").ToList();
            CollectionAssert.AreEquivalent(new[] { "Core", "Gameplay", "Base", "Features", "Foundation", "Integrations" }, list);
            Assert.Less(list.IndexOf("Core"), list.IndexOf("Base"));
            Assert.Less(list.IndexOf("Gameplay"), list.IndexOf("Base"));
            Assert.Less(list.IndexOf("Base"), list.IndexOf("Features"));
            Assert.Less(list.IndexOf("Features"), list.IndexOf("Integrations"));
            Assert.Less(list.IndexOf("Foundation"), list.IndexOf("Integrations"));
        }

        [Test]
        public void ResolveRejectsUnknown()
        {
            Assert.Throws<System.ArgumentException>(() => Hub.Resolve("Core", "NotAnInstalledGroup"));
        }

        [Test]
        public void ScanReportsCurrentEditorPackagesAndScenes()
        {
            var snapshot = Hub.Scan();
            Assert.AreEqual(UnityEngine.Application.unityVersion, snapshot.unity);
            Assert.IsTrue(snapshot.packages.Any(p => p.StartsWith("com.cysharp.unitask@") && p.Length > "com.cysharp.unitask@".Length));
            Assert.IsTrue(snapshot.scenes.Any(p => p.EndsWith("Foundation Playground.unity")));
        }

        [TestCase(0, 0, true, "Create")]
        [TestCase(0, 0, false, "Missing")]
        [TestCase(1, 0, true, "Reuse")]
        [TestCase(1, 0, false, "Reuse")]
        [TestCase(2, 0, true, "Conflict")]
        [TestCase(1, 1, true, "Conflict")]
        [TestCase(0, 1, false, "Conflict")]
        public void DecideAvoidsDuplicateOrAmbiguousObjects(int compatible, int ambiguous, bool creatable, string expected)
        {
            Assert.AreEqual(expected, Hub.Decide(compatible, ambiguous, creatable));
        }

        [Test]
        public void MissingPackagesUsesInstalledVersionsAndExactPackageIds()
        {
            const string task = "com.cysharp.unitask";
            const string tween = "com.kyrylokuzyk.primetween";
            string[] groups = { "Core", "Gameplay", "Core" };
            CollectionAssert.AreEquivalent(new[] { task, tween }, Hub.MissingPackages(groups, new string[0]));
            CollectionAssert.AreEquivalent(new[] { tween }, Hub.MissingPackages(groups, new[] { task + "@2.5.0", tween + ".extensions@1.0.0" }));
            Assert.IsEmpty(Hub.MissingPackages(groups, new[] { task + "@2.5.0", tween + "@1.4.10" }));
        }
    }
}
