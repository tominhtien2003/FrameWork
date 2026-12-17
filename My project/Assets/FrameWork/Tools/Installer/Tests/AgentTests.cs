using System.Linq;
using System.IO;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public sealed class AgentTests
    {
        const string Start = "<!-- FRAMEWORK_AGENTS_START -->";
        const string End = "<!-- FRAMEWORK_AGENTS_END -->";

        static void WithProject(System.Action<string> test)
        {
            var root = Path.Combine(Path.GetTempPath(), "HubAgents-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Assets"));
                Directory.CreateDirectory(Path.Combine(root, "ProjectSettings"));
                Directory.CreateDirectory(Path.Combine(root, ".codex", "agents"));
                test(root);
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public void UpdateBacksUpManagedAgentWithoutInstallingRouting()
        {
            WithProject(root =>
            {
                const string old = "name = \"qa_engineer\"\ndescription = \"Old QA\"\ndeveloper_instructions = \"Test\"\n";
                string relative = Path.Combine(".codex", "agents", "qa-engineer.toml");
                File.WriteAllText(Path.Combine(root, relative), old);
                using var sha = System.Security.Cryptography.SHA256.Create();
                var hash = System.BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(old))).Replace("-", "");
                File.WriteAllText(Path.Combine(root, "ProjectSettings", "FrameWorkAgents.txt"), "qa_engineer " + hash + "\n");
                Hub.PreviewAgents(root, new[] { "qa_engineer" }, false).Apply();
                var backup = Directory.GetDirectories(Path.Combine(root, ".ai"), "AgentBackup-*").Single();
                Assert.AreEqual(old, File.ReadAllText(Path.Combine(backup, relative)));
                Assert.AreEqual(Hub.AgentCatalog()["qa_engineer"], File.ReadAllText(Path.Combine(root, relative)));
                Assert.IsFalse(File.Exists(Path.Combine(root, "AGENTS.md")));
            });
        }

        [Test]
        public void FailedBackupRollsBackNewAgents()
        {
            WithProject(root =>
            {
                string agents = Path.Combine(root, "AGENTS.md");
                File.WriteAllText(agents, "Original");
                File.WriteAllText(Path.Combine(root, ".ai"), "Block directory");
                var plan = Hub.PreviewAgents(root, new[] { "qa_engineer" });
                Assert.Catch<IOException>(() => plan.Apply());
                Assert.AreEqual("Original", File.ReadAllText(agents));
                Assert.IsEmpty(Directory.GetFiles(Path.Combine(root, ".codex", "agents"), "*.toml"));
                Assert.IsFalse(File.Exists(Path.Combine(root, "ProjectSettings", "FrameWorkAgents.txt")));
            });
        }

        [Test]
        public void InstallPreservesGameAgentAndCodingRulesAndRejectsLocalEdits()
        {
            WithProject(root =>
            {
                var folder = Path.Combine(root, ".codex", "agents");
                var local = Path.Combine(folder, "custom.toml");
                var agents = Path.Combine(root, "AGENTS.md");
                const string coding = "<!-- FRAMEWORK_RULES_START -->\nCoding rules\n<!-- FRAMEWORK_RULES_END -->";
                const string role = "name = \"game_local\"\ndescription = \"Game role\"\ndeveloper_instructions = \"Review game\"";
                File.WriteAllText(local, role);
                File.WriteAllText(agents, coding);
                var plan = Hub.PreviewAgents(root, Hub.AgentNames);
                Assert.Greater(plan.Changes, 0);
                Assert.IsNotEmpty(plan.Actions);
                Assert.AreEqual(1, Directory.GetFiles(folder, "*.toml").Length);
                plan.Apply();
                Assert.AreEqual(role, File.ReadAllText(local));
                StringAssert.Contains(coding, File.ReadAllText(agents));
                foreach (string name in Hub.AgentNames)
                    Assert.IsTrue(File.Exists(Path.Combine(folder, Hub.AgentFile(name))), name);
                Assert.AreEqual(0, Hub.PreviewAgents(root, Hub.AgentNames).Changes);
                File.AppendAllText(Path.Combine(folder, Hub.AgentFile("qa_engineer")), "\n# local");
                Assert.Throws<System.InvalidOperationException>(() => Hub.PreviewAgents(root, Hub.AgentNames));
            });
        }

        [Test]
        public void AddsElevenRolesWithoutRewritingTheFourOriginalRoles()
        {
            WithProject(root =>
            {
                var originals = Hub.AgentNames.Take(4).ToDictionary(id => id,
                    id => Hub.AgentCatalog()[id].TrimEnd('\n').Replace("FRAMEWORK_OVERVIEW.md nếu có và", "FRAMEWORK_OVERVIEW.md và"));
                string folder = Path.Combine(root, ".codex", "agents");
                foreach (var pair in originals)
                    File.WriteAllText(Path.Combine(folder, Hub.AgentFile(pair.Key)), pair.Value);
                Hub.PreviewAgents(root, Hub.AgentNames).Apply();
                Assert.AreEqual(15, Directory.GetFiles(folder, "*.toml").Length);
                foreach (var pair in originals)
                    Assert.AreEqual(pair.Value, File.ReadAllText(Path.Combine(folder, Hub.AgentFile(pair.Key))));
                Assert.AreEqual(0, Hub.PreviewAgents(root, Hub.AgentNames).Changes);
            });
        }

        [Test]
        public void NarrowerPresetDoesNotRemovePreviouslyInstalledRolesFromRouting()
        {
            WithProject(root =>
            {
                Hub.PreviewAgents(root, Hub.AgentNames).Apply();
                var guide = Path.Combine(root, "AGENTS.md");
                var before = File.ReadAllText(guide);
                var core = Hub.AgentNames.Take(4).ToArray();
                Assert.AreEqual(0, Hub.PreviewAgents(root, core).Changes);
                Assert.AreEqual(before, File.ReadAllText(guide));
                File.Delete(Path.Combine(root, ".codex", "agents", Hub.AgentFile("project_memory_agent")));
                Hub.PreviewAgents(root, core).Apply();
                StringAssert.DoesNotContain("project_memory_agent", File.ReadAllText(guide));
                StringAssert.Contains("gameplay_engineer", File.ReadAllText(guide));
            });
        }

        [Test]
        public void RefusesToReplaceDelegationOverlappingCodingRules()
        {
            const string ruleStart = "<!-- FRAMEWORK_RULES_START -->";
            const string ruleEnd = "<!-- FRAMEWORK_RULES_END -->";
            foreach (string guide in new[] { Start + ruleStart + ruleEnd + End, ruleStart + Start + End + ruleEnd,
                Start + ruleStart + End + ruleEnd, ruleStart + Start + ruleEnd + End })
                Assert.Throws<System.InvalidOperationException>(() => Hub.MergeDelegation(guide, new[] { "qa_engineer" }));
        }

        [Test]
        public void InstallRejectsStalePreviewBeforeWritingAgents()
        {
            WithProject(root =>
            {
                var path = Path.Combine(root, "AGENTS.md");
                File.WriteAllText(path, "old");
                var plan = Hub.PreviewAgents(root, Hub.AgentNames);
                File.WriteAllText(path, "new");
                Assert.Throws<System.InvalidOperationException>(() => plan.Apply());
                Assert.AreEqual("new", File.ReadAllText(path));
                Assert.IsEmpty(Directory.GetFiles(Path.Combine(root, ".codex", "agents"), "*.toml"));
            });
        }

        [Test]
        public void InstallRejectsDuplicateRoleInAnotherFile()
        {
            WithProject(root =>
            {
                File.WriteAllText(Path.Combine(root, ".codex", "agents", "different.toml"), Hub.AgentCatalog()["qa_engineer"]);
                Assert.Throws<System.InvalidOperationException>(() => Hub.PreviewAgents(root, Hub.AgentNames));
            });
        }

        [Test]
        public void DelegationReplacesOnlyManagedSectionAndFiltersRoles()
        {
            const string before = "Game rules\r\n";
            const string after = "\nLocal notes";
            var all = Hub.AgentCatalog().Keys.ToArray();
            var text = Hub.MergeDelegation(before + Start + "\nold rules\n" + End + after, all);
            StringAssert.StartsWith(before + Start, text);
            StringAssert.EndsWith(End + after, text);
            StringAssert.DoesNotContain("old rules", text);
            Assert.AreEqual(text, Hub.MergeDelegation(text, all));
            foreach (string name in all) StringAssert.Contains(name, text);
            var limited = Hub.MergeDelegation(text, new[] { "qa_engineer" });
            StringAssert.Contains("qa_engineer", limited);
            StringAssert.DoesNotContain("gameplay_engineer", limited);
        }

        [TestCase(Start)]
        [TestCase(End)]
        [TestCase(Start + End + Start + End)]
        public void InvalidDelegationMarkersAreRejected(string text)
        {
            Assert.Throws<System.InvalidOperationException>(() => Hub.MergeDelegation(text, new[] { "qa_engineer" }));
        }

        [Test]
        public void CatalogKeepsFourOriginalAndElevenGameRoles()
        {
            var catalog = Hub.AgentCatalog();
            var originals = new[] { "framework_architect", "framework_reviewer", "performance_engineer", "qa_engineer" };
            var game = new[]
            {
                "game_designer", "gameplay_engineer", "game_balance_engineer", "ui_ux_designer",
                "technical_artist", "game_feel_designer", "data_engineer", "framework_reuse_agent",
                "bug_investigator", "build_engineer", "project_memory_agent"
            };
            Assert.AreEqual(15, catalog.Count);
            CollectionAssert.AreEquivalent(originals.Concat(game), catalog.Keys);
        }

        [Test]
        public void EachAgentHasMatchingTomlNameAndNonemptyInstructions()
        {
            foreach (var pair in Hub.AgentCatalog())
            {
                var lines = pair.Value.Split('\n').Select(line => line.Trim()).ToArray();
                CollectionAssert.Contains(lines, "name = \"" + pair.Key + "\"");
                StringAssert.IsMatch("(?m)^description\\s*=\\s*\"[^\\r\\n\"]+\"", pair.Value, pair.Key);
                StringAssert.IsMatch("(?m)^developer_instructions\\s*=\\s*\"+\\s*[^\\s\"]", pair.Value, pair.Key);
            }
        }
    }
}
