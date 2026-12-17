using System;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public sealed class DevelopmentTests
    {
        [TestCase("Shop", "data_engineer")]
        [TestCase("Save", "framework_architect")]
        public void ContextIncludesTaskOwnerCatalogsAndChangeImpact(string task, string role)
        {
            string context = ContextBuilder.Build(task,
                new[] { "Assets/FrameWork/Features/ShopService.cs" });
            foreach (string section in new[] { "Task Planner", "API Catalog", "Prefab Catalog",
                         "Feature Registry", "Change Impact", role })
                StringAssert.Contains(section, context);
            StringAssert.Contains("ShopService", context);
        }

        [Test]
        public void BlankTaskCannotGenerateContext()
        {
            Assert.Catch<ArgumentException>(() => ContextBuilder.Build("  ", Array.Empty<string>()));
        }

        [Test]
        public void TestSourceCreatesOneUnverifiedCasePerCriterion()
        {
            string source = DevelopmentPanel.TestSource("ShopProbe", "Buy one\r\nSell two");
            Assert.AreEqual(2, source.Split(new[] { "Assert.Inconclusive" }, StringSplitOptions.None).Length - 1);
            StringAssert.Contains("Buy one", source);
            StringAssert.Contains("Sell two", source);
            StringAssert.DoesNotContain("Assert.Pass", source);
        }

        [TestCase("../Escape", "criterion")]
        [TestCase("Invalid/Name", "criterion")]
        [TestCase("ShopProbe", "  ")]
        public void InvalidTestInputFailsBeforeGeneration(string name, string criteria)
        {
            Assert.Catch<ArgumentException>(() => DevelopmentPanel.TestSource(name, criteria));
        }

        [Test]
        public void MergePreservesLocalNotesAndRejectsAmbiguousSections()
        {
            string first = DevelopmentPanel.Merge("before\n", "old context") + "\nafter";
            string updated = DevelopmentPanel.Merge(first, "new context");
            StringAssert.StartsWith("before\n", updated);
            StringAssert.EndsWith("\nafter", updated);
            StringAssert.Contains("new context", updated);
            StringAssert.DoesNotContain("old context", updated);
            Assert.AreEqual(updated, DevelopmentPanel.Merge(updated, "new context"));
            Assert.Throws<InvalidOperationException>(() => DevelopmentPanel.Merge(first + first, "next"));
        }
    }
}
