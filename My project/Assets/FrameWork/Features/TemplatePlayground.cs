using System;
using UnityEngine;

namespace FrameWork
{
    public interface ITemplateGame
    {
        string Status { get; }
        string[] Actions { get; }
        bool Won { get; }
        void Act(int index, float now);
        void Tick(float now);
    }

    public sealed class TemplatePlayground : MonoBehaviour
    {
        [SerializeField] string preset = "Runner";
        [SerializeField] TextAsset config;
        string key;
        ITemplateGame game;
        float start;
        GUIStyle heading, body, middle;
        GUISkin skin;
        float Now => Time.time - start;

        public static ITemplateGame Create(string preset, string saveKey)
        {
            switch (preset)
            {
                case "Runner": case "Survivor": case "Tower Defense": return new ActionTemplates(preset);
                case "Idle Tycoon": case "RPG": case "Farming": case "Merge":
                    return new EconomyTemplates(preset, saveKey);
                default: throw new ArgumentException(nameof(preset));
            }
        }

        public static string ReadPreset(string csv)
        {
            string[] lines = csv.Trim().TrimStart('\uFEFF').Split('\n');
            string[] Cells(string line)
            {
                var cells = line.Trim().Split(',');
                for (int i = 0; i < cells.Length; i++)
                {
                    string cell = cells[i];
                    if (cell.Length >= 2 && cell[0] == '"' && cell[cell.Length - 1] == '"')
                        cells[i] = cell.Substring(1, cell.Length - 2);
                    if (cells[i].Contains("\"")) throw new FormatException("Invalid template cell");
                }
                return cells;
            }
            if (lines.Length != 2 || string.Join(",", Cells(lines[0])) != "id,preset,num_level")
                throw new FormatException("Expected id,preset,num_level and one Start row");
            var row = Cells(lines[1]);
            if (row.Length != 3 || row[0] != "Start") throw new FormatException("Invalid Start row");
            return row[1].Trim();
        }

        void Start()
        {
            if (config) preset = ReadPreset(config.text);
            Restart();
        }

        void Restart()
        {
            Clear();
            key = "fw.template.demo." + Guid.NewGuid().ToString("N");
            game = Create(preset, key);
            start = Time.time;
        }

        void Clear()
        {
            if (key != null && PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        void OnDestroy() => Clear();
        void Update() { if (game != null && !game.Won) game.Tick(Now); }

        void OnGUI()
        {
            if (game == null || Screen.width <= 0 || Screen.height <= 0) return;
            var original = GUI.matrix;
            var color = GUI.color;
            float scale = Mathf.Min(Screen.width / 880f, Screen.height / 540f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 880 * scale) / 2,
                (Screen.height - 540 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            try
            {
                GUI.color = new Color(.06f, .11f, .16f);
                GUI.DrawTexture(new Rect(0, 0, 880, 540), Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (skin != GUI.skin)
                {
                    skin = GUI.skin;
                    heading = new GUIStyle(skin.label) { fontSize = 29, fontStyle = FontStyle.Bold };
                    body = new GUIStyle(skin.label) { fontSize = 19, wordWrap = true };
                    middle = new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                }
                GUI.Label(new Rect(30, 15, 630, 50), preset, heading);
                if (GUI.Button(new Rect(697, 20, 150, 39), "Chơi lại")) Restart();
                GUI.Label(new Rect(30, 72, 820, 94), game.Status, body);
                var area = new Rect(30, 170, 820, 243);
                if (game is ActionTemplates active) active.Draw(area);
                else
                {
                    GUI.Label(area, game.Won ? "Hoàn thành!" : "Chọn hành động bên dưới", middle);
                }
                var actions = game.Actions;
                float width = 832f / Mathf.Max(1, actions.Length);
                for (int i = 0; i < actions.Length && !game.Won; i++)
                    if (GUI.Button(new Rect(30 + i * width, 445, width - 12, 65), actions[i]))
                        game.Act(i, Now);
                if (game.Won) GUI.Label(new Rect(30, 450, 800, 60), "Đã đạt mục tiêu", heading);
            }
            finally { GUI.color = color; GUI.matrix = original; }
        }
    }
}
