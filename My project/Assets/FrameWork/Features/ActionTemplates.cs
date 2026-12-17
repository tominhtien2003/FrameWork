using System;
using UnityEngine;

namespace FrameWork
{
    public sealed class ActionTemplates : ITemplateGame
    {
        const int Goal = 8;
        readonly bool runner, tower;
        readonly Combatant player = new Combatant(3, 0, 3);
        readonly Progression progress = new Progression(new[] { 2, 4, 6 });
        readonly Ability shot = new Ability(2, 0, .28f, 1);
        readonly Ability burst = new Ability(10, 1, 1, 1);
        Combatant enemy = new Combatant(4);
        int wave, lane, gun, coins = 2;
        float time, nextShot, flash = -1;
        public bool Won => wave == Goal && player.IsAlive;
        public string[] Actions { get; }
        string status, progressLabel;
        (int wave, int hp, int mana, int gun, int coins) shown;
        public string Status
        {
            get
            {
                if (Won) return "Thắng! Hoàn thành 8 chặng.";
                if (!player.IsAlive) return "Thua. Hãy thử lại!";
                var state = (wave, player.Hp, player.Mana, gun, coins);
                if (status != null && state == shown) return status;
                shown = state;
                string hint = runner ? $"Né ô đỏ. Chọn làn {1 + wave % 2}." :
                    tower ? $"Tháp cấp {gun}/4 · {coins} xu · Xây tháp để tự bắn." :
                    $"Bắn trước khi địch tới! Còn {player.Mana} đạn nổ.";
                return status = $"Chặng {wave + 1}/{Goal} · HP {player.Hp} · {hint}";
            }
        }

        public ActionTemplates(string preset)
        {
            runner = preset == "Runner";
            tower = preset == "Tower Defense";
            if (!runner && !tower && preset != "Survivor") throw new ArgumentException(nameof(preset));
            Actions = runner ? new[] { "Làn 1", "Làn 2" } :
                tower ? new[] { "Xây / nâng (2 xu)", "Sửa (1 xu)" } : new[] { "Bắn", "Đạn nổ" };
        }

        public void Act(int index, float now)
        {
            Tick(now);
            if (Won || !player.IsAlive || index < 0 || index > 1 || now != time) return;
            if (runner) lane = index;
            else if (tower)
            {
                if (index == 0 && coins >= 2 && gun < 4) { coins -= 2; gun++; }
                if (index == 1 && coins > 0 && player.Heal(1) > 0) coins--;
            }
            else if ((index == 0 ? shot : burst).TryCast(player, enemy, 1, time)) flash = time;
        }

        public void Tick(float now)
        {
            if (!(now >= time) || float.IsInfinity(now)) return;
            time = now;
            while (!Won && player.IsAlive)
            {
                float end = (wave + 1) * 2;
                if (tower)
                {
                    while (nextShot <= now && nextShot < end)
                    {
                        if (gun > 0 && enemy.IsAlive)
                        {
                            enemy.TakeDamage(gun);
                            flash = nextShot;
                        }
                        nextShot += .4f;
                    }
                }
                if (now < end) return;
                if (runner ? lane != wave % 2 : enemy.IsAlive) player.TakeDamage(1);
                else { progress.AddXp(1); coins++; progressLabel = null; }
                wave++;
                nextShot = end;
                enemy = new Combatant(2 + progress.Level * 2);
            }
        }

        public void Draw(Rect area)
        {
            var previous = GUI.color;
            void Box(float x, float y, float w, float h, Color color)
            {
                GUI.color = color;
                GUI.DrawTexture(new Rect(area.x + x * area.width, area.y + y * area.height,
                    w * area.width, h * area.height), Texture2D.whiteTexture);
            }
            var teal = new Color(.22f, .93f, .77f);
            var coral = new Color(1, .32f, .24f);
            Box(0, 0, 1, 1, new Color(.05f, .09f, .17f));
            for (int i = 0; i < Goal; i++)
                Box(.04f + i * .116f, .08f, .105f, .03f, i < wave ? teal : Color.gray);
            float y = runner ? .32f + lane * .36f : .5f;
            float x = .9f - .78f * Mathf.Clamp01((time - wave * 2) / 2);
            for (int i = 0; i < (runner ? 2 : 1); i++)
                Box(.05f, runner ? .41f + i * .36f : .59f, .9f, .014f, Color.gray);
            Box(.09f, y - .09f, .06f, .18f, teal);
            if (tower && gun > 0) Box(.12f, y - .08f, gun * .02f, .05f, Color.yellow);
            if (!Won && player.IsAlive && (runner || enemy.IsAlive))
            {
                float ey = runner ? .32f + (1 - wave % 2) * .36f : .5f;
                Box(x - .03f, ey - .09f, .06f, .18f, coral);
                if (!runner) Box(x - .04f, ey - .16f, .08f * enemy.Hp / enemy.MaxHp, .025f, coral);
                if (time - flash < .12f) Box(.12f, y, x - .12f, .015f, Color.yellow);
            }
            GUI.color = Color.white;
            progressLabel ??= $"Cấp {progress.Level}   •   {progress.Xp} XP";
            GUI.Label(new Rect(area.x + 8, area.yMax - 24, area.width, 24), progressLabel);
            GUI.color = previous;
        }
    }
}
