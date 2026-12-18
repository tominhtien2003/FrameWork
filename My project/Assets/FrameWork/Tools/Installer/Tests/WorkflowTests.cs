using System.Linq;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public sealed class WorkflowTests
    {
        [TestCase("Hỏi API Movement", "Quick")]
        [TestCase("Sửa typo", "Quick")]
        [TestCase("Thêm enemy", "Standard")]
        [TestCase("Sửa nhỏ lỗi mất dữ liệu", "Production")]
        [TestCase("Tích hợp IAP", "Production")]
        [TestCase("Chuẩn bị release", "Production")]
        public void TaskSelectsLevel(string task, string expected)
        {
            Assert.AreEqual(expected, ProductionWorkflow.Select(task));
        }

        [Test]
        public void SensitivePathOverridesQuickTask()
        {
            Assert.AreEqual("Production", ProductionWorkflow.Select("Sửa typo",
                "Assets/Game/Enemy.cs", "Assets/FrameWork/Foundation/SaveService.cs"));
        }

        [Test]
        public void ProductionRequiresEvidenceForEveryGateAndFailureOverridesMissingEvidence()
        {
            const string level = "Production";
            var gates = ProductionWorkflow.Gates(level);
            Assert.GreaterOrEqual(gates.Length, 2);
            var evidence = gates.ToDictionary(id => id, id => "PASS: bằng chứng " + id);
            Assert.AreEqual("PASS", ProductionWorkflow.Evaluate(level, evidence));
            evidence[gates[0]] = "PASS";
            Assert.AreEqual("WAIT", ProductionWorkflow.Evaluate(level, evidence));
            evidence[gates[0]] = "PASS:   ";
            Assert.AreEqual("WAIT", ProductionWorkflow.Evaluate(level, evidence));
            evidence.Remove(gates[0]);
            Assert.AreEqual("WAIT", ProductionWorkflow.Evaluate(level, evidence));
            evidence[gates[1]] = "FAIL: lỗi biên dịch";
            Assert.AreEqual("FAIL", ProductionWorkflow.Evaluate(level, evidence));
        }

        [Test]
        public void QuickContextOmitsApiCatalog()
        {
            string context = ContextBuilder.Build("Hỏi API Movement");
            StringAssert.Contains("Quick", context);
            StringAssert.DoesNotContain("API Catalog", context);
        }

        [Test]
        public void ProductionContextIncludesReviewAndQa()
        {
            string context = ContextBuilder.Build("Sửa nhỏ lỗi mất dữ liệu");
            StringAssert.Contains("Production", context);
            StringAssert.Contains("framework_reviewer", context);
            StringAssert.Contains("qa_engineer", context);
        }
    }
}
