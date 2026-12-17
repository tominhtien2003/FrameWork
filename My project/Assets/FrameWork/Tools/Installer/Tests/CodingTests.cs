using System.Collections.Generic;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public sealed class CodingTests
    {
        [Test]
        public void ProtectsConcurrentChangesAndUnknownConfigVersions()
        {
            Assert.Throws<System.InvalidOperationException>(() => Hub.CheckUnchanged("before","after"));
            Assert.Throws<System.InvalidOperationException>(() => Hub.CheckUnchanged(null,"new file"));
            Assert.Throws<System.ArgumentException>(() => Hub.CodingConfig.Parse("{\"version\":2}"));
        }

        [Test]
        public void ReportsIncludeLocationAndRespectDisabledChecks()
        {
            var p = new Hub.CodingConfig { performance = false, asyncSafety = false };
            var findings = Hub.Analyze(p, new[] { "Assets/0_Game/Probe.cs" },
                new[] { "class Probe {\n private int Bad; async void Update(){Destroy(x);task.Wait();} }" });
            Assert.AreEqual(1,findings.Length);
            var text = Hub.FormatReport(1,findings);
            StringAssert.Contains("Assets/0_Game/Probe.cs:2",text);
            StringAssert.Contains("FW003",text);
            StringAssert.Contains("Scripts 0",Hub.FormatReport(0,System.Array.Empty<Hub.Finding>()));
        }

        [Test]
        public void RoslynDistinguishesCallbacksFromStringsAndComments()
        {
            string source = "class Bad { private int Count;\nvoid Update(){ /* Instantiate(); */ var s = \"Destroy()\";\nGetComponent<Foo>(); }\nasync void Run(){ task.Wait(); }}";
            var results = Hub.Analyze(new Hub.CodingConfig { prefix = "Br_" }, new[] { "Probe.cs" }, new[] { source });
            CollectionAssert.AreEquivalent(new[] { "FW001","FW002","FW003","FW004","FW005" },
                System.Array.ConvertAll(results,x => x.id));
            Assert.AreEqual(3,System.Array.Find(results,x => x.id == "FW001").line);
        }

        [Test]
        public void TemplatesHonorStyleAndRejectTraversal()
        {
            var p = new Hub.CodingConfig { prefix = "Br_", rootNamespace = "Game.Logic", regions = false };
            foreach (Hub.ScriptKind k in System.Enum.GetValues(typeof(Hub.ScriptKind)))
            {
                var source = Hub.Template(p,"Enemy",k,out var file);
                StringAssert.Contains("namespace Game.Logic",source);
                StringAssert.Contains("class " + System.IO.Path.GetFileNameWithoutExtension(file),source);
                StringAssert.DoesNotContain("#region",source);
            }
            Assert.Throws<System.ArgumentException>(() => Hub.Template(p,"../Enemy",Hub.ScriptKind.Plain,out _));
            Assert.Throws<System.ArgumentException>(() => Hub.Template(p,"class",Hub.ScriptKind.Plain,out _));
        }

        [Test]
        public void EditorConfigPreservesProjectSectionsAndRejectsBrokenMarkers()
        {
            var p = new Hub.CodingConfig();
            const string local = "[*.cs]\nindent_size = 2\n";
            string output = Hub.MergeEditorConfig("root = true\n" + local,p);
            Assert.IsTrue(output.StartsWith("root = true\n") && output.EndsWith(local));
            Assert.AreEqual(output, Hub.MergeEditorConfig(output,p));
            Assert.Throws<System.InvalidOperationException>(() => Hub.MergeEditorConfig("# FRAMEWORK_STYLE_START",p));
            StringAssert.Contains("CodingRules",Hub.MergeRules("local"));
        }

        [Test]
        public void CodingDocsRespectActiveProfile()
        {
            var profile = new Hub.CodingConfig { custom = "Dùng component game", prefix = "Br_", performance = false };
            var rules = Hub.Rules(profile);
            StringAssert.Contains(profile.custom, rules["CodingRules/CODING_STANDARDS.md"]);
            StringAssert.Contains("Br_", rules["CodingRules/NAMING_CONVENTIONS.md"]);
            StringAssert.Contains("đã tắt", rules["CodingRules/PERFORMANCE.md"]);
            StringAssert.Contains("CodingRules/UI_RULES.md",Hub.Documents()["INDEX.md"]);
        }

        [Test]
        public void PanelExportValidatesBeforeReplacingFile()
        {
            var path = System.IO.Path.GetTempFileName();
            try
            {
                System.IO.File.Delete(path);
                var p = new Hub.CodingConfig { prefix = "Br_" };
                p.Save(path);
                p.prefix = "1abc";
                Assert.Throws<System.ArgumentException>(() => p.Save(path));
                Assert.AreEqual("Br_", Hub.CodingConfig.Parse(System.IO.File.ReadAllText(path)).prefix);
            }
            finally { System.IO.File.Delete(path); }
        }

        [Test]
        public void PresetsKeepProjectIdentityAndCustomRules()
        {
            var config = new Hub.CodingConfig { prefix = "Br_", custom = "Local" };
            var guides = new HashSet<string>();
            foreach (string name in Hub.Presets)
            {
                Hub.SelectPreset(config, name);
                Assert.IsTrue(guides.Add(Hub.PresetGuide(name)));
                Assert.AreEqual("Local", config.custom);
                Assert.AreEqual("Br_", config.prefix);
                config.Validate();
            }
            Assert.AreEqual(7, guides.Count);
            Assert.Throws<System.ArgumentException>(() => Hub.SelectPreset(config,"unknown"));
        }

        [Test]
        public void ProfileRoundTripRejectsUnsafeIdentifiers()
        {
            var p = new Hub.CodingConfig { prefix = "Br_", custom = "Giữ tên file" };
            Assert.AreEqual(p.custom, Hub.CodingConfig.Parse(UnityEngine.JsonUtility.ToJson(p)).custom);
            p.rootNamespace = "Game.class";
            Assert.Throws<System.ArgumentException>(p.Validate);
            p.rootNamespace = "Game";
            p.prefix = "../";
            Assert.Throws<System.ArgumentException>(p.Validate);
            Assert.Throws<System.ArgumentException>(() => Hub.CodingConfig.Parse("{}"));
        }

        [Test]
        public void StandardsCoverAllTwelveDocuments()
        {
            Dictionary<string, string> docs = Hub.Standards();
            CollectionAssert.AreEquivalent(new[]
            {
                "CODING_STANDARDS.md", "NAMING_CONVENTIONS.md", "ARCHITECTURE.md",
                "PERFORMANCE.md", "MEMORY_MANAGEMENT.md", "UNITY_RULES.md",
                "ASYNC_RULES.md", "UI_RULES.md", "DATA_RULES.md",
                "EDITOR_RULES.md", "TESTING_RULES.md", "AI_WORKFLOW.md"
            }, docs.Keys);
            foreach (var entry in docs)
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), entry.Key);
        }
    }
}
