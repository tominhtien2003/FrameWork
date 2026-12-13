using System;
using UnityEngine;

namespace FrameWork.Examples
{
    /// <summary>Đồng hồ lịch riêng để mô phỏng mà không thay đổi thời điểm nhận thưởng của game.</summary>
    public sealed class GameSystemsPlayground : MonoBehaviour
    {
        [Tooltip("StatBlock của nhân vật mẫu. Cần chỉ số speed có giá trị ban đầu 10.")]
        public StatBlock actor;
        [Tooltip("Cổng kiểm tra cấp độ, tốc độ và giờ mở cửa. Xem asset Demo Unlock để đổi điều kiện.")]
        public ConditionGate gate;
        [Tooltip("Thời gian hiệu lực của buff cộng 20% tốc độ, tính theo giây gameplay. Tạm dừng sẽ giữ nguyên thời gian còn lại.")]
        [Min(1)] public float buffSeconds = 15;

        private static readonly DateTime StartUtc = new DateTime(2027, 1, 31, 21, 59, 50, DateTimeKind.Utc);
        private GameClock clock;
        private int level;
        private float remaining, position, savedScale, savedSpeed;
        private bool equipped, savedPause;
        private GUIStyle title, body, button, heading, number;
        public bool Unlocked => gate.IsOpen;
        public float Speed => actor.Get("speed");

        private void OnEnable()
        {
            savedScale = Time.timeScale;
            savedSpeed = GameTime.Speed;
            savedPause = GameTime.IsPaused;
            RestartDemo();
        }

        private void OnDisable()
        {
            GameTime.Resume();
            GameTime.Speed = savedSpeed;
            if (savedPause) GameTime.Pause();
            Time.timeScale = savedScale;
        }

        public void RestartDemo()
        {
            GameTime.Resume();
            GameTime.Speed = 1;
            actor.Stats.ClearSource("demo.gear");
            actor.Stats.ClearSource("demo.buff");
            level = 4;
            equipped = false;
            position = remaining = 0;
            clock = new GameClock(() => StartUtc, offsetMinutes: 420, resetHour: 5);
            gate.Context.Clock = clock;
            gate.SetValue("level", level);
        }

        public void LevelUp() => gate.SetValue("level", ++level);
        public void Equip()
        {
            if (equipped) actor.Stats.ClearSource("demo.gear");
            else actor.Stats.AddFlat("speed", 5, "demo.gear");
            equipped = !equipped;
            gate.Refresh();
        }

        public void Buff()
        {
            actor.Stats.ClearSource("demo.buff");
            remaining = buffSeconds;
            actor.Stats.AddPercent("speed", 20, "demo.buff", remaining);
            gate.Refresh();
        }

        public void NextDay() => Advance(clock.Today.AddDays(1).AddHours(5) - clock.Now);
        private void Advance(TimeSpan duration)
        {
            clock.Advance(duration);
            gate.Refresh();
        }

        private void LateUpdate()
        {
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            position = Mathf.Repeat(position + Speed * Time.deltaTime * 0.018f, 1);
            gate.Refresh();
        }

        private static Color Ink => new Color(0.069f, 0.11f, 0.18f);
        private static Color Mint => new Color(0.37f, 0.9f, 0.75f);
        private static Color Gold => new Color(1, 0.78f, 0.43f);

        private static void Paint(float x, float y, float width, float height, Color tint)
        {
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static GUIStyle Label(int size, Color tint, bool bold = false) => new GUIStyle(GUI.skin.label)
        {
            fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = TextAnchor.MiddleLeft, normal = { textColor = tint }
        };

        private bool Press(int x, int y, int width, string text)
        {
            var rect = new Rect(x, y, width, 42);
            Paint(x, y, width, 42, rect.Contains(Event.current.mousePosition)
                ? new Color(0.21f, 0.37f, 0.49f) : new Color(0.15f, 0.25f, 0.37f));
            return GUI.Button(rect, text, button);
        }

        private void OnGUI()
        {
            if (clock == null) return;
            if (title == null)
            {
                title = Label(32, Color.white, true);
                heading = Label(17, Mint, true);
                number = Label(26, Gold, true);
                body = Label(17, new Color(0.83f, 0.89f, 0.97f));
                button = Label(16, Color.white, true);
                button.alignment = TextAnchor.MiddleCenter;
            }
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1180f, Screen.height / 680f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1180 * scale) / 2,
                (Screen.height - 680 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            GUI.Label(new Rect(30, 18, 790, 53), "Game Systems Playground", title);
            GUI.Label(new Rect(31, 72, 1000, 31), "Tăng cấp, trang bị giày, bật buff rồi tiến 10 giây để thử mở cổng.", body);
            if (Press(978, 34, 172, "Chơi lại")) RestartDemo();
            for (int i = 0; i < 3; i++) Paint(30 + i * 380, 126, 360, 421, Ink);

            GUI.Label(new Rect(50, 145, 320, 30), "01    GAME TIME", heading);
            GUI.Label(new Rect(50, 185, 320, 45), clock.Now.ToString("HH:mm:ss   dd/MM/yyyy"), number);
            GUI.Label(new Rect(50, 231, 320, 32), "UTC+7   /   Đổi ngày lúc 05:00", body);
            GUI.Label(new Rect(50, 265, 320, 32), $"Ngày game     {clock.Today:dd/MM/yyyy}", body);
            GUI.Label(new Rect(50, 297, 320, 32), $"Đầu tuần        {clock.WeekStart:dd/MM/yyyy}", body);
            GUI.Label(new Rect(50, 329, 320, 32), $"Đầu tháng      {clock.MonthStart:dd/MM/yyyy}", body);
            if (Press(50, 388, 153, "+10 giây")) Advance(TimeSpan.FromSeconds(10));
            if (Press(215, 388, 153, "Sang ngày")) NextDay();
            if (Press(50, 442, 153, "Lùi 1 ngày")) Advance(TimeSpan.FromDays(-1));
            if (Press(215, 442, 153, "+1 giờ")) Advance(TimeSpan.FromHours(1));
            GUI.Label(new Rect(50, 494, 325, 36), clock.ClockRewound ? "Đã phát hiện giờ bị lùi" : "Đồng hồ mô phỏng riêng", body);

            GUI.Label(new Rect(430, 145, 320, 30), "02    STAT SYSTEM", heading);
            GUI.Label(new Rect(430, 185, 320, 45), $"Tốc độ    {Speed:0.##}", number);
            GUI.Label(new Rect(430, 235, 320, 35), $"Cơ bản 10     Giày +{(equipped ? 5 : 0)}     Buff {(remaining > 0 ? 20 : 0)}%", body);
            Paint(432, 293, 315, 6, Color.gray);
            Paint(432 + 301 * position, 289, 14, 14, Mint);
            GUI.Label(new Rect(430, 323, 315, 40), $"Thời gian buff còn lại   {remaining:0.0} s", body);
            if (Press(430, 388, 153, equipped ? "Tháo giày" : "Đeo giày +5")) Equip();
            if (Press(595, 388, 153, "Buff +20%")) Buff();
            if (Press(430, 442, 153, GameTime.IsPaused ? "Tiếp tục" : "Tạm dừng"))
            {
                if (GameTime.IsPaused) GameTime.Resume(); else GameTime.Pause();
            }
            if (Press(595, 442, 153, $"Tốc độ x{GameTime.Speed:0.#}"))
                GameTime.Speed = GameTime.Speed == 1 ? 0.5f : GameTime.Speed == 0.5f ? 2 : 1;
            GUI.Label(new Rect(430, 494, 320, 36), "Bấm tốc độ để đổi 1 / 0,5 / 2", body);

            GUI.Label(new Rect(810, 145, 320, 30), "03    CONDITION SYSTEM", heading);
            GUI.Label(new Rect(810, 185, 320, 45), Unlocked ? "Đã mở cổng" : "Cổng đang khóa", number);
            GUI.Label(new Rect(810, 239, 315, 36), $"Cấp độ     {level} / 5", level >= 5 ? heading : body);
            GUI.Label(new Rect(810, 282, 315, 36), $"Tốc độ     {Speed:0.##} / 18", Speed >= 18 ? heading : body);
            GUI.Label(new Rect(810, 325, 315, 36), "Giờ mở     từ 05:00", clock.Now.Hour >= 5 ? heading : body);
            if (Press(810, 388, 320, "Tăng 1 cấp")) LevelUp();
            GUI.Label(new Rect(810, 450, 320, 75), "Cả ba điều kiện phải cùng đúng.\nThử tháo giày hoặc chờ hết buff.", body);
            Paint(30, 572, 1120, 72, Ink);
            Paint(30, 572, 6, 72, Unlocked ? Mint : Gold);
            GUI.Label(new Rect(52, 580, 1080, 56), "Tạm dừng chỉ đóng băng gameplay. Các nút đổi giờ chỉ tác động đến đồng hồ mẫu, không sửa dữ liệu nhận thưởng.", body);
            GUI.matrix = matrix;
        }
    }
}
