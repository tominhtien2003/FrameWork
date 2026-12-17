using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class GameDataWindow : EditorWindow
    {
        [SerializeField] GameTable table = new GameTable {
            columns = new[] { "id", "num_value" }, rows = Array.Empty<GameTable.Row>()
        };
        Vector2 scroll;
        string report;
        int column = 1;
        double start = 100, factor = 1.25;

        [MenuItem("Tools/FrameWork/Game Data Editor")]
        public static void Open() => GetWindow<GameDataWindow>("Game Data");

        void OnEnable() => Undo.undoRedoPerformed += Refresh;
        void OnDisable() => Undo.undoRedoPerformed -= Refresh;
        void Refresh() { report = null; Repaint(); }

        void Change(Action edit)
        {
            Undo.RecordObject(this, "Edit Game Data");
            edit();
            Refresh();
        }

        static void Check(GameTable data)
        {
            if (data == null || data.columns == null || data.columns.Length == 0 || data.rows == null ||
                data.rows.Any(row => row?.cells == null || row.cells.Length != data.columns.Length))
                throw new FormatException("Bảng thiếu cột hoặc có hàng sai kích thước.");
            var issues = data.Validate();
            if (issues.Length > 0) throw new FormatException(string.Join("\n", issues));
        }

        void Import(bool compare)
        {
            var path = EditorUtility.OpenFilePanelWithFilters("Chọn bảng", "", new[] { "Game Data", "csv,json" });
            if (string.IsNullOrEmpty(path)) return;
            string text = File.ReadAllText(path);
            var data = path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? JsonUtility.FromJson<GameTable>(text) : GameTable.Parse(text);
            Check(data);
            if (compare)
            {
                Check(table);
                var differences = table.Diff(data);
                report = differences.Length == 0 ? "Hai bảng giống nhau." : string.Join("\n", differences);
            }
            else Change(() => table = data);
        }

        void Export(string extension)
        {
            Check(table);
            var content = extension == "cs" ? table.GenerateIds() :
                extension == "csv" ? table.Csv() : JsonUtility.ToJson(table, true);
            string path = EditorUtility.SaveFilePanel("Xuất bảng", "", extension == "cs" ? "GameIds" : "GameData", extension);
            if (string.IsNullOrEmpty(path)) return;
            if (!path.EndsWith("." + extension, StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Cần đuôi ." + extension);
            string backup = null;
            if (File.Exists(path))
            {
                string dir = Directory.CreateDirectory("Library/FrameWorkDataBackups").FullName;
                backup = Path.Combine(dir, Guid.NewGuid().ToString("N") + "-" + Path.GetFileName(path));
                File.Copy(path, backup);
            }
            File.WriteAllText(path, content);
            report = path + (backup == null ? "" : "\nBackup " + backup);
            AssetDatabase.Refresh();
        }

        void AddRow()
        {
            int index = table.rows.Length;
            string id;
            do { id = "Item_" + ++index; } while (table.rows.Any(r => r.cells[0] == id));
            var cells = table.columns.Select(c => c.StartsWith("num_", StringComparison.Ordinal) ? "0" : "").ToArray();
            cells[0] = id;
            Array.Resize(ref table.rows, table.rows.Length + 1);
            table.rows[table.rows.Length - 1] = new GameTable.Row { cells = cells };
        }

        void Growth()
        {
            column = EditorGUILayout.Popup("Cột tăng trưởng", Mathf.Clamp(column, 0, table.columns.Length - 1), table.columns);
            if (!table.columns[column].StartsWith("num_", StringComparison.Ordinal)) return;
            start = EditorGUILayout.DoubleField("Giá trị đầu", start);
            factor = EditorGUILayout.DoubleField("Hệ số mỗi hàng", factor);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool preview = GUILayout.Button("Xem trước");
                bool apply = GUILayout.Button("Áp dụng toàn cột");
                if (!preview && !apply) return;
                var values = new string[table.rows.Length];
                for (int i = 0; i < values.Length; i++)
                {
                    double value = start * Math.Pow(factor, i);
                    if (double.IsNaN(value) || double.IsInfinity(value)) throw new OverflowException("Giá trị vượt giới hạn.");
                    values[i] = value.ToString("G15", CultureInfo.InvariantCulture);
                }
                if (preview) report = string.Join("\n", values.Select((v, i) => table.rows[i].cells[0] + " = " + v));
                else Change(() => {
                    for (int i = 0; i < values.Length; i++) table.rows[i].cells[column] = values[i];
                });
            }
        }

        void OnGUI()
        {
            try
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Nhập")) Import(false);
                    if (GUILayout.Button("So sánh")) Import(true);
                    if (GUILayout.Button("CSV")) Export("csv");
                    if (GUILayout.Button("JSON")) Export("json");
                    if (GUILayout.Button("Sinh ID C#")) Export("cs");
                    if (GUILayout.Button("Kiểm tra")) { Check(table); report = "Hợp lệ."; }
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("+ Hàng")) Change(AddRow);
                    if (GUILayout.Button("+ Cột")) Change(() => {
                        int n = table.columns.Length;
                        Array.Resize(ref table.columns, n + 1);
                        table.columns[n] = "field_" + n;
                        foreach (var row in table.rows) { Array.Resize(ref row.cells, n + 1); row.cells[n] = ""; }
                    });
                    if (GUILayout.Button("Undo")) { Undo.PerformUndo(); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("Redo")) { Undo.PerformRedo(); GUIUtility.ExitGUI(); }
                }
                Growth();
                using var view = new EditorGUILayout.ScrollViewScope(scroll);
                scroll = view.scrollPosition;
                if (!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report, MessageType.Info);
                for (int i = -1; i < table.rows.Length; i++)
                {
                    using var line = new EditorGUILayout.HorizontalScope();
                    var cells = i < 0 ? table.columns : table.rows[i].cells;
                    for (int j = 0; j < cells.Length; j++)
                    {
                        using var locked = new EditorGUI.DisabledScope(i < 0 && j == 0);
                        string value = EditorGUILayout.TextField(cells[j] ?? "", GUILayout.Width(150));
                        if (value != (cells[j] ?? "")) Change(() => cells[j] = value);
                    }
                    if (i >= 0 && GUILayout.Button("Xóa", GUILayout.Width(50)))
                    {
                        Change(() => table.rows = table.rows.Where((_, k) => k != i).ToArray());
                        GUIUtility.ExitGUI();
                    }
                }
            }
            catch (ExitGUIException) { throw; }
            catch (Exception ex) { report = ex.Message; Repaint(); }
        }
    }
}
