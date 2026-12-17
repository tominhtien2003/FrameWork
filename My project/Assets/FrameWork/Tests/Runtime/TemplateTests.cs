using System;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class TemplateTests
    {
        string key;

        [TestCase("Runner")]
        [TestCase("Survivor")]
        [TestCase("Tower Defense")]
        public void UnchangedStatusReusesText(string preset)
        {
            var game = new ActionTemplates(preset);
            var original = game.Status;
            Assert.IsNotEmpty(original);
            Assert.AreSame(original, game.Status);
            using var probe = new RuntimeAllocationTests.AllocationProbe();
            for (int i = 0; i < 1000; i++) GC.KeepAlive(game.Status);
            probe.Verify();
            game.Tick(2.1f);
            Assert.AreNotEqual(original, game.Status);
            Assert.AreSame(game.Status, game.Status);
        }

        [Test]
        public void TemplateReadsQuotedGameTableExport()
        {
            Assert.AreEqual("Idle Tycoon", TemplatePlayground.ReadPreset(
                "\"id\",\"preset\",\"num_level\"\r\n\"Start\",\"Idle Tycoon\",\"1\""));
        }

        [SetUp]
        public void Setup() => key = "test.template." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void Cleanup() => PlayerPrefs.DeleteKey(key);

        ITemplateGame StartGame(string preset)
        {
            var game = TemplatePlayground.Create(preset, key);
            Assert.IsNotNull(game);
            Assert.IsNotEmpty(game.Status);
            Assert.IsNotEmpty(game.Actions);
            Assert.IsFalse(game.Won);
            return game;
        }

        [TestCase("Idle Tycoon")]
        [TestCase("Farming")]
        [TestCase("Merge")]
        [TestCase("RPG")]
        public void EconomyGameRequiresFinalActionToWin(string preset)
        {
            var game = StartGame(preset);
            Assert.GreaterOrEqual(game.Actions.Length, 3);
            game.Act(0, 0);
            float finish;
            switch (preset)
            {
                case "Idle Tycoon":
                    game.Tick(2);
                    game.Act(1, 2);
                    game.Act(0, 2);
                    finish = 4;
                    break;
                case "Farming":
                    finish = 3;
                    break;
                default:
                    game.Act(0, 0);
                    finish = 0;
                    break;
            }
            game.Tick(finish);
            game.Act(1, finish);
            Assert.IsFalse(game.Won, game.Status);
            game.Act(2, finish);
            Assert.IsTrue(game.Won, game.Status);
        }

        [TestCase("Survivor")]
        [TestCase("Tower Defense")]
        [TestCase("Runner")]
        public void ActionGameCanWinWithTimedInputs(string preset)
        {
            var game = StartGame(preset);
            for (int i = 0; i <= 300 && !game.Won; i++)
            {
                float now = i * 0.1f;
                game.Tick(now);
                if (!game.Won)
                    game.Act(preset == "Runner" ? (i / 20) % 2 : 0, now);
            }
            Assert.IsTrue(game.Won, game.Status);
        }

        [TestCase("Survivor")]
        [TestCase("Tower Defense")]
        [TestCase("Runner")]
        public void ActionGameLosesWithoutInput(string preset)
        {
            var game = StartGame(preset);
            for (int i = 0; i <= 300; i++) game.Tick(i * 0.1f);
            Assert.IsFalse(game.Won);
            StringAssert.Contains("Thua", game.Status);
        }
    }
}
