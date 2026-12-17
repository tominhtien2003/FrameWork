using System;
using NUnit.Framework;

namespace FrameWork.Tests
{
    public sealed class BalanceTests
    {
        [Test]
        public void TenThousandFirstStrikeWinsTrackPityEconomyAndLevelTimes()
        {
            var config = new BalanceConfig
            {
                battles = 10000, damage = 5, critPercent = 100, enemyHp = 10,
                playerHp = 1, enemyDamage = 1, pity = 10, rareWeight = 1,
                xpPerWin = 10, thresholds = new[] { 10, 21, 100001 },
                incomePerWin = 300000, costPerBattle = 250000, secondsPerTurn = 2
            };
            var result = BalanceSimulator.Run(config);
            Assert.AreEqual(10000, result.wins);
            Assert.AreEqual(0, result.losses);
            Assert.That(result.rareDrops, Is.InRange(1000, 10000));
            Assert.AreEqual(3000000000L, result.income);
            Assert.AreEqual(2500000000L, result.cost);
            Assert.AreEqual(20000, result.seconds);
            Assert.AreEqual(3, result.level);
            CollectionAssert.AreEqual(new long[] { 0, 2, 6, -1 }, result.levelSeconds);
            Assert.IsNotEmpty(result.warnings);
        }

        [Test]
        public void LosingEveryBattleChargesCostsWithoutRewards()
        {
            var result = BalanceSimulator.Run(new BalanceConfig
            {
                battles = 5, damage = 5, enemyHp = 11, enemyDamage = 2, playerHp = 4,
                critPercent = 0, secondsPerTurn = 3, costPerBattle = 7,
                thresholds = new[] { 1 }
            });
            Assert.AreEqual(0, result.wins);
            Assert.AreEqual(5, result.losses);
            Assert.AreEqual(35, result.cost);
            Assert.AreEqual(0, result.income);
            Assert.AreEqual(0, result.rareDrops);
            Assert.AreEqual(30, result.seconds);
            Assert.AreEqual(1, result.level);
            CollectionAssert.AreEqual(new long[] { 0, -1 }, result.levelSeconds);
        }

        [Test]
        public void SameSeedReproducesMixedBattlesAndLoot()
        {
            var config = new BalanceConfig
            {
                seed = 17, battles = 1000, damage = 10, enemyHp = 20,
                enemyDamage = 1, playerHp = 1, critPercent = 50, pity = 0
            };
            var first = BalanceSimulator.Run(config);
            var second = BalanceSimulator.Run(config);
            Assert.That(first.wins, Is.InRange(1, 999));
            Assert.AreEqual(1000, first.wins + first.losses);
            Assert.AreEqual(first.wins, second.wins);
            Assert.AreEqual(first.rareDrops, second.rareDrops);
            CollectionAssert.AreEqual(first.levelSeconds, second.levelSeconds);
        }

        [TestCase(0, 50, 5)]
        [TestCase(1, -1, 5)]
        [TestCase(1, 101, 5)]
        [TestCase(1, 50, 0)]
        [TestCase(1, 50, 100)]
        public void InvalidSimulationInputsAreRejected(int battles, int crit, int rare)
        {
            Assert.Catch<ArgumentException>(() => BalanceSimulator.Run(new BalanceConfig
                { battles = battles, critPercent = crit, rareWeight = rare }));
        }
    }
}
