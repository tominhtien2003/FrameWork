using NUnit.Framework;
using System.IO;
using UnityEngine;

namespace FrameWork.Installer.Tests
{
    public sealed class GameTableTests
    {
        [Test]
        public void CsvAndJsonPreserveQuotedFieldsAndEmptyCells()
        {
            var table = GameTable.Parse("id,label,num_cost,ref_next\r\n" +
                "Bronze,\"Mũ, \"\"đồng\"\"\n+1\",1.25,Silver\r\nSilver,,2,Bronze\r\n");
            foreach (var copy in new[] { table, GameTable.Parse(table.Csv()),
                         JsonUtility.FromJson<GameTable>(JsonUtility.ToJson(table)) })
            {
                CollectionAssert.AreEqual(new[] { "id", "label", "num_cost", "ref_next" }, copy.columns);
                Assert.AreEqual(2, copy.rows.Length);
                CollectionAssert.AreEqual(new[] { "Bronze", "Mũ, \"đồng\"\n+1", "1.25", "Silver" }, copy.rows[0].cells);
                CollectionAssert.AreEqual(new[] { "Silver", "", "2", "Bronze" }, copy.rows[1].cells);
                Assert.IsEmpty(copy.Validate());
                Assert.IsEmpty(table.Diff(copy));
            }
        }

        [TestCase("id,label\nGold,a\nGold,b")]
        [TestCase("id,label\n,a")]
        [TestCase("id,label\n2Gold,a")]
        [TestCase("id,label\nGold-X,a")]
        [TestCase("id,label\nGameIds,a")]
        [TestCase("id,ref_next\nGold,Missing")]
        [TestCase("id,num_price\nGold,free")]
        [TestCase("id,num_price\nGold,NaN")]
        public void InvalidDataProducesDiagnostics(string csv)
        {
            Assert.IsNotEmpty(GameTable.Parse(csv).Validate());
        }

        [Test]
        public void KeywordsAreEscapedAndBuildValidationOnlyReadsOptInTables()
        {
            StringAssert.Contains("@class", GameTable.Parse("id,label\nclass,a").GenerateIds());
            var path = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid() + ".table.csv");
            try
            {
                System.IO.File.WriteAllText(path, "id,ref_item\nA,B");
                Assert.IsNotEmpty(GameConfigValidator.ValidateFiles(new[] { path }));
                System.IO.File.WriteAllText(path, "id,ref_item\nA,A");
                Assert.IsEmpty(GameConfigValidator.ValidateFiles(new[] { path, path + ".csv" }));
            }
            finally { System.IO.File.Delete(path); }
        }

        [Test]
        public void OnlyGeneratedGameConfigsRequireOneStartRowWithKnownPreset()
        {
            string name = "ConfigProbe" + System.Guid.NewGuid().ToString("N");
            string root = Path.Combine(Application.temporaryCachePath, name);
            string path = Path.Combine(root, "Data", "Config.table.csv");
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Data"));
                string[] Check(string text)
                {
                    File.WriteAllText(path, text);
                    return GameConfigValidator.ValidateFiles(new[] { path });
                }
                const string header = "id,preset,num_level\n";
                Assert.IsEmpty(Check(header + "Start,Unknown,1"));
                Directory.CreateDirectory(Path.Combine(root, "Runtime"));
                Directory.CreateDirectory(Path.Combine(root, "Prefabs"));
                File.WriteAllText(Path.Combine(root, "Runtime", "Game." + name + ".asmdef"), "{}");
                File.WriteAllText(Path.Combine(root, "Prefabs", "Root.prefab"), "");
                Assert.IsNotEmpty(Check(header + "Start,Unknown,1"));
                Assert.IsNotEmpty(Check(header + "Start,Runner,1\nExtra,Runner,2"));
                Assert.IsNotEmpty(Check("id,label\nStart,Runner"));
                Assert.IsNotEmpty(Check(header + "Other,Runner,1"));
                Assert.IsEmpty(Check(GameTable.Parse(header + "Start,Idle Tycoon,1").Csv()));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void DiffDetectsEditsAdditionsAndRemovals()
        {
            var original = GameTable.Parse("id,num_hp\nKnight,100");
            var updated = GameTable.Parse("id,num_hp\nKnight,101");
            var expanded = GameTable.Parse("id,num_hp\nKnight,100\nArcher,50");
            Assert.IsNotEmpty(original.Diff(updated));
            Assert.IsNotEmpty(original.Diff(expanded));
            Assert.IsNotEmpty(expanded.Diff(original));
            Assert.IsNotEmpty(expanded.Diff(GameTable.Parse("id,num_hp\nArcher,50\nKnight,100")));
            Assert.AreEqual("100", original.rows[0].cells[1]);
        }

        [Test]
        public void CodeUsesIdsAndExcludesDisplayText()
        {
            var table = GameTable.Parse("id,label\nCoin_1,Gold currency\nRuby,Gems");
            var code = table.GenerateIds();
            StringAssert.Contains("Coin_1", code);
            StringAssert.Contains("Ruby", code);
            StringAssert.DoesNotContain("Gold currency", code);
            Assert.AreEqual(code, table.GenerateIds());
        }
    }
}
