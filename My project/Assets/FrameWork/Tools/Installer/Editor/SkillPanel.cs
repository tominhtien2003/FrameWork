using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    internal sealed class SkillPanel
    {
        string[][] rows;
        bool[] enabled;
        Vector2 scroll;
        string summary, error;
        const string Settings = FrameworkKnowledge.SkillSettings;
        const string Header = "# FrameWork Unity Skills v1";

        void Load(string file)
        {
            var data = FrameworkKnowledge.SkillRows(Hub.Root + "/Tools/Installer");
            if (data.Length == 0) throw new InvalidDataException("Thiếu Editor/UnitySkills.txt");
            var lines = file == null ? Array.Empty<string>() : File.ReadAllLines(file);
            if (file != null && file != Settings && lines.FirstOrDefault() != Header)
                throw new InvalidDataException("Sai phiên bản hồ sơ.");
            var options = lines.Where(l => l.Length > 0 && !l.StartsWith("#")).ToArray();
            if (options.Any(l => !data.Any(r => l == "+" + r[0] || l == "-" + r[0])) ||
                options.GroupBy(l => l.Substring(1)).Any(g => g.Count() > 1))
                throw new InvalidDataException("ID lạ hoặc trùng trong hồ sơ.");
            var duplicates = data.SelectMany(r => r[2].Split(',')).GroupBy(t => t.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1).Select(g => g.Key);
            summary = "Unity " + Application.unityVersion + " · " + data.Length + " skills · Từ khóa chung: " +
                string.Join(", ", duplicates.DefaultIfEmpty("không có"));
            rows = data;
            enabled = rows.Select(r => FrameworkKnowledge.SkillEnabled(r[0], options)).ToArray();
            error = null;
        }

        void Save(string file)
        {
            if (string.IsNullOrEmpty(file)) return;
            var lines = new[] { Header }.Concat(rows.Select((r,i) => (enabled[i] ? "+" : "-") + r[0]));
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, lines);
                if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
                error = null;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public void Draw()
        {
            try
            {
                if (GUILayout.Button("Đọc lại danh mục và cấu hình project") || (rows == null && error == null))
                    Load(File.Exists(Settings) ? Settings : null);
                if (rows != null)
                {
                    EditorGUILayout.HelpBox(summary, MessageType.Info);
                    if (!Application.unityVersion.StartsWith("6000.3.", StringComparison.Ordinal))
                        EditorGUILayout.HelpBox("Hướng dẫn soạn cho Unity 6000.3. Kiểm tra API trước khi áp dụng.", MessageType.Warning);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Nhập để xem trước"))
                        {
                            string file = EditorUtility.OpenFilePanel("FrameWork Skills", "", "txt");
                            if (file.Length > 0) Load(file);
                        }
                        if (GUILayout.Button("Xuất cấu hình"))
                            Save(EditorUtility.SaveFilePanel("FrameWork Skills", "", "FrameWorkSkills", "txt"));
                        if (GUILayout.Button("Áp dụng cho project")) Save(Settings);
                    }
                    EditorGUILayout.LabelField("Chỉ lưu lựa chọn. Nội dung đi cùng Tools/Installer. Di chuột lên tên để đọc.");
                    scroll = EditorGUILayout.BeginScrollView(scroll);
                    for (int i = 0; i < rows.Length; i++)
                    {
                        var r = rows[i];
                        enabled[i] = EditorGUILayout.ToggleLeft(new GUIContent(r[0] + "   ·   " + r[1], r[3]), enabled[i]);
                    }
                    EditorGUILayout.EndScrollView();
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
            {
                error = e.Message;
            }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
        }
    }
}
