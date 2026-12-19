using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public class DependencyGraphTests
    {
        [Test]
        public void NearestOwnerGuidCycleAndMultipleRoots()
        {
            var graph = new DependencyGraph("Sample");
            graph.Add("Sample/A.asmdef", new DependencyGraph.Definition { name = "A", references = new[] { "B" } }, "abc");
            graph.Add("Sample/Sub/B.asmdef", new DependencyGraph.Definition { name = "B", references = new[] { "GUID:abc" } }, "def");
            graph.Add("Sample/Pool/B.asmref", new DependencyGraph.Definition { reference = "GUID:def" }, "");
            Assert.AreEqual("B", graph.Owner("Sample/Pool/File.cs.meta"));
            Assert.IsNull(graph.Owner("Sample2/Foo.cs"));
            StringAssert.Contains("Impact: A <- B", graph.Report("A"));
            StringAssert.Contains("Affected consumers: 0", graph.Report("A", "B", "A"));
            StringAssert.Contains("Unmapped:", graph.Report("Sample/Art.prefab"));
        }

        [Test]
        public void InstalledGraphMapsInstallerAndSuggestsItsTests()
        {
            var graph = DependencyGraph.Scan();
            string report = graph.Report(Hub.Root + "/Tools/Installer/Editor/DependencyGraph.cs");
            StringAssert.Contains("EditMode: FrameWork.Installer.Editor.Tests", report);
            StringAssert.Contains("FrameWork.Installer.Editor ->", graph.Report());
        }
    }
}
