using System;
using System.IO;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public sealed class GeneratorTests
    {
        [Test]
        public void PreviewListsGameAssetsWithoutCreatingThem()
        {
            string name = "Probe" + Guid.NewGuid().ToString("N");
            string root = "Assets/0_Game/" + name;
            CollectionAssert.Contains(GameGenerator.Presets, "Idle Tycoon");
            foreach (string preset in GameGenerator.Presets)
            {
                var files = GameGenerator.Preview(name, preset);
                foreach (string path in new[] { "Scenes/Main.unity", "Prefabs/Root.prefab",
                    "Data/Config.table.csv", "Runtime/" + name + "Feature.cs",
                    "Tests/" + name + "Tests.cs", "README.md" })
                    CollectionAssert.Contains(files, root + "/" + path);
                Assert.IsFalse(Directory.Exists(root));
            }
        }

        [TestCase("../Outside")]
        [TestCase("Bad/Child")]
        [TestCase("1Game")]
        [TestCase("")]
        public void RejectsUnsafeGameNames(string name)
        {
            Assert.Catch<ArgumentException>(() => GameGenerator.Preview(name, GameGenerator.Presets[0]));
        }

        [Test]
        public void ExistingGameIsNeverOverwritten()
        {
            const string parent = "Assets/0_Game";
            bool createdParent = !Directory.Exists(parent);
            string name = "Probe" + Guid.NewGuid().ToString("N");
            string root = parent + "/" + name;
            string marker = root + "/README.md";
            Directory.CreateDirectory(root);
            try
            {
                File.WriteAllText(marker, "local");
                Assert.Catch<IOException>(() => GameGenerator.Preview(name, GameGenerator.Presets[0]));
                Assert.Catch<IOException>(() => GameGenerator.Generate(name, GameGenerator.Presets[0]));
                Assert.AreEqual("local", File.ReadAllText(marker));
                Assert.AreEqual(1, Directory.GetFileSystemEntries(root).Length);
            }
            finally
            {
                File.Delete(marker);
                Directory.Delete(root);
                if (createdParent && Directory.GetFileSystemEntries(parent).Length == 0)
                    Directory.Delete(parent);
            }
        }

        [Test]
        public void DependenciesIncludeIndirectRequirementsAndOnlyInstalledBlockers()
        {
            CollectionAssert.AreEquivalent(new[] { "Core", "Gameplay", "Base", "Foundation",
                "Features", "Integrations" }, ModuleDashboard.Preview("Integrations"));
            CollectionAssert.AreEquivalent(new[] { "Base", "Features", "Integrations" },
                ModuleDashboard.Blockers("Core", "Core", "Base", "Features", "Integrations", "Foundation"));
            Assert.IsEmpty(ModuleDashboard.Blockers("Core", "Core", "Foundation"));
            Assert.Catch<ArgumentException>(() => ModuleDashboard.Blockers("Unknown", "Core"));
        }
    }
}
