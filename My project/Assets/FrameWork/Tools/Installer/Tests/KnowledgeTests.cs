using System;
using System.IO;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public sealed class KnowledgeTests
    {
        string root, source, output, pool, index;

        [SetUp]
        public void CreateFixture()
        {
            root = Path.Combine(Path.GetTempPath(), "FrameworkKnowledge-" + Guid.NewGuid().ToString("N"));
            source = Path.Combine(root, "FrameWork");
            output = Path.Combine(root, "Knowledge");
            pool = Path.Combine(output, "Pool.md");
            index = Path.Combine(output, "INDEX.md");
            Directory.CreateDirectory(Path.Combine(source, "Pool"));
            WriteApi("RentItem");
        }

        [TearDown]
        public void RemoveFixture()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        void WriteApi(string method)
        {
            File.WriteAllText(Path.Combine(source, "Pool", "Foo.cs"),
                $"public class RentalService\n{{\n    public void {method}() {{ }}\n}}\n");
        }

        [Test]
        public void ContractsAreBoundToInstalledTypesAndSupportUnaccentedQueries()
        {
            WriteHints("Pool|spawn|Giới hạn");
            File.WriteAllLines(Path.Combine(source, "Tools/Installer/Editor/Capabilities.txt"), new[]
            {
                "RentalService|thuê vật|Kiểm tra tồn kho",
                "AbsentService|vật giả|Không cài"
            });
            Build();
            CollectionAssert.AreEqual(new[] { "Pool.md" }, FrameworkKnowledge.Find(output, "thue vat"));
            CollectionAssert.IsEmpty(FrameworkKnowledge.Find(output, "vật giả"));
            StringAssert.Contains("Kiểm tra tồn kho", File.ReadAllText(pool));
            StringAssert.DoesNotContain("AbsentService", File.ReadAllText(pool));
        }

        void Build() => FrameworkKnowledge.Build(source, output);

        void WriteHints(params string[] rows)
        {
            string editor = Path.Combine(source, "Tools", "Installer", "Editor");
            Directory.CreateDirectory(editor);
            File.WriteAllLines(Path.Combine(editor, "KnowledgeHints.txt"), rows);
        }

        [Test]
        public void LookupMatchesTypesAndVietnamesePhrasesOnlyWhenRelevant()
        {
            WriteHints("Pool|sinh đạn,spawn|Gợi ý");
            Build();
            var expected = new[] { "Pool.md" };
            CollectionAssert.AreEqual(expected, FrameworkKnowledge.Find(output, "Use RentalService."));
            CollectionAssert.AreEqual(expected, FrameworkKnowledge.Find(output, "Tự động sinh đạn!"));
            CollectionAssert.IsEmpty(FrameworkKnowledge.Find(output, "Thay màu bầu trời"));
        }

        [Test]
        public void LookupCapsSharedKeywordAtFourPages()
        {
            var rows = new string[5];
            for (int i = 0; i < rows.Length; i++)
            {
                string name = "Custom" + i;
                string folder = Path.Combine(source, name);
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "Item.cs"), $"public class Item{i} {{ }}");
                rows[i] = name + "|spawn|Gợi ý";
            }
            WriteHints(rows);
            Build();
            Assert.AreEqual(4, FrameworkKnowledge.Find(output, "spawn").Length);
        }

        [Test]
        public void RebuildPreservesManualEditsToGeneratedPages()
        {
            Build();
            File.AppendAllText(pool, "Local annotation");
            string edited = File.ReadAllText(pool);
            WriteApi("GiveBack");
            Assert.Throws<IOException>(Build);
            Assert.AreEqual(edited, File.ReadAllText(pool));
        }

        [Test]
        public void PublicApiTracksSourceEdits()
        {
            Build();
            StringAssert.Contains("Pool", File.ReadAllText(index));
            string before = File.ReadAllText(pool);
            StringAssert.Contains("Pool/Foo.cs", before);
            StringAssert.Contains("RentalService", before);
            StringAssert.Contains("RentItem", before);
            WriteApi("GiveBack");
            Build();
            string after = File.ReadAllText(pool);
            StringAssert.Contains("GiveBack", after);
            StringAssert.DoesNotContain("RentItem", after);
        }

        [Test]
        public void UnchangedFilesKeepTheirTimestamps()
        {
            Build();
            var past = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(pool, past);
            File.SetLastWriteTimeUtc(index, past);
            Build();
            Assert.AreEqual(past, File.GetLastWriteTimeUtc(pool));
            Assert.AreEqual(past, File.GetLastWriteTimeUtc(index));
        }

        [Test]
        public void RenameAndDeletionRemoveOnlyGeneratedPages()
        {
            Build();
            string personal = Path.Combine(output, "Notes.md");
            File.WriteAllText(personal, "My notes");
            string renamed = Path.Combine(source, "CustomRental");
            Directory.Move(Path.Combine(source, "Pool"), renamed);
            Build();
            Assert.IsFalse(File.Exists(pool));
            string page = Path.Combine(output, "CustomRental.md");
            StringAssert.Contains("CustomRental/Foo.cs", File.ReadAllText(page));
            StringAssert.Contains("CustomRental", File.ReadAllText(index));
            Directory.Delete(renamed, true);
            Build();
            Assert.IsFalse(File.Exists(page));
            StringAssert.DoesNotContain("CustomRental", File.ReadAllText(index));
            Assert.AreEqual("My notes", File.ReadAllText(personal));
        }
    }
}
