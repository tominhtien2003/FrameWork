using System;
using System.Collections.Generic;

namespace FrameWork
{
    [Serializable]
    public sealed class BalanceConfig
    {
        public int seed = 42, battles = 10000;
        public int playerHp = 100, enemyHp = 80, damage = 12, enemyDamage = 10, critPercent = 20;
        public int rareWeight = 5, pity = 20;
        public int xpPerWin = 10, incomePerWin = 20, costPerBattle = 8;
        public int secondsPerTurn = 1, minLevelSeconds = 30, maxLevelSeconds = 600;
        public int[] thresholds = { 100, 300, 600 };
    }

    [Serializable]
    public sealed class BalanceResult
    {
        public int wins, losses, rareDrops, level;
        public long income, cost, seconds;
        public long[] levelSeconds;
        public string[] warnings;
    }

    /// <summary>Trận độc lập, hồi đầy HP. Người chơi đánh trước, mỗi lượt gồm cả phản công nếu còn sống.</summary>
    public static class BalanceSimulator
    {
        public static BalanceResult Run(BalanceConfig config)
        {
            var c = config ?? throw new ArgumentNullException(nameof(config));
            if (c.battles < 1 || c.battles > 1000000 || c.playerHp <= 0 || c.enemyHp <= 0 ||
                c.damage <= 0 || c.enemyDamage <= 0 || c.critPercent < 0 || c.critPercent > 100 ||
                c.rareWeight < 1 || c.rareWeight > 99 || c.pity < 0 || c.xpPerWin < 0 ||
                c.incomePerWin < 0 || c.costPerBattle < 0 || c.secondsPerTurn <= 0 ||
                c.minLevelSeconds < 0 || c.maxLevelSeconds < c.minLevelSeconds)
                throw new ArgumentOutOfRangeException(nameof(config));
            long worstTurns = Math.Min((c.enemyHp - 1) / c.damage, (c.playerHp - 1) / c.enemyDamage) + 1L;
            if (worstTurns * c.battles > 10000000L)
                throw new ArgumentOutOfRangeException(nameof(config), "Giảm số trận hoặc HP để không vượt 10 triệu lượt.");

            var progression = new Progression(c.thresholds);
            var random = new Random(c.seed);
            var loot = new LootTable(c.seed ^ 0x12345678, c.pity,
                new LootTable.Entry("win", "normal", 100 - c.rareWeight),
                new LootTable.Entry("win", "rare", c.rareWeight, true));
            var warnings = new List<string>();
            var result = new BalanceResult
            {
                cost = (long)c.costPerBattle * c.battles,
                levelSeconds = new long[c.thresholds.Length + 1],
                level = 1
            };
            for (int i = 1; i < result.levelSeconds.Length; i++) result.levelSeconds[i] = -1;
            for (int i = 0; i < c.battles; i++)
            {
                var player = new Combatant(c.playerHp);
                var enemy = new Combatant(c.enemyHp);
                while (player.IsAlive && enemy.IsAlive)
                {
                    result.seconds += c.secondsPerTurn;
                    enemy.TakeDamage(c.damage, random.Next(100) < c.critPercent);
                    if (enemy.IsAlive) player.TakeDamage(c.enemyDamage);
                }
                if (!player.IsAlive)
                {
                    result.losses++;
                    continue;
                }
                result.wins++;
                result.income += c.incomePerWin;
                if (loot.Roll("win") == "rare") result.rareDrops++;
                progression.AddXp(c.xpPerWin);
                while (result.level < progression.Level)
                {
                    long elapsed = result.seconds - result.levelSeconds[result.level - 1];
                    result.levelSeconds[result.level++] = result.seconds;
                    if (elapsed < c.minLevelSeconds) warnings.Add($"Cấp {result.level} quá nhanh ({elapsed} giây).");
                    if (elapsed > c.maxLevelSeconds) warnings.Add($"Cấp {result.level} quá chậm ({elapsed} giây).");
                }
            }
            if (result.level < result.levelSeconds.Length)
                warnings.Add($"Chưa đạt cấp {result.level + 1} sau {result.seconds} giây.");
            if (result.cost > result.income) warnings.Add("Tổng chi vượt thu.");
            result.warnings = warnings.ToArray();
            return result;
        }
    }
}
