using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomEditor(typeof(LocalizationTable))]
    internal sealed class LocalizationTableEditor : UnityEditor.Editor
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string StarterPath = ResourcesFolder + "/" + LocalizationTable.ResourceName + ".asset";

        [MenuItem("Tools/FrameWork/Localization/Create or Open Table")]
        private static void OpenTable()
        {
            LocalizationTable table = Resources.Load<LocalizationTable>(LocalizationTable.ResourceName);
            if (table == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(StarterPath) != null)
                {
                    Debug.LogError("Localization: đường dẫn tạo bảng dịch đã được dùng.");
                    return;
                }
                if (!AssetDatabase.IsValidFolder(ResourcesFolder))
                    AssetDatabase.CreateFolder("Assets", "Resources");

                table = CreateInstance<LocalizationTable>();
                table.languages = new[]
                {
                    MakeLanguage(SystemLanguage.English, "Play", "Coins: {0}"),
                    MakeLanguage(SystemLanguage.Vietnamese, "Chơi", "Xu: {0}")
                };
                AssetDatabase.CreateAsset(table, StarterPath);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = table;
            EditorGUIUtility.PingObject(table);
        }

        private static LocalizationTable.Language MakeLanguage(SystemLanguage language, string play, string coins)
        {
            return new LocalizationTable.Language
            {
                language = language,
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "ui.play", text = play },
                    new LocalizationTable.Entry { key = "ui.coins", text = coins }
                }
            };
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Import CSV (thay bảng dịch)"))
                {
                    string path = EditorUtility.OpenFilePanel("Localization CSV", "", "csv");
                    if (!string.IsNullOrEmpty(path))
                    {
                        try
                        {
                            LocalizationCsv.Import((LocalizationTable)target, System.IO.File.ReadAllText(path));
                            serializedObject.Update();
                            Validate((LocalizationTable)target);
                        }
                        catch (Exception error) { Debug.LogError(error.Message, target); }
                    }
                }
            }
            if (GUILayout.Button("Kiểm tra bảng dịch")) Validate((LocalizationTable)target);
        }

        private static void Validate(LocalizationTable table)
        {
            var byLanguage = new Dictionary<SystemLanguage, HashSet<string>>();
            var allKeys = new HashSet<string>(StringComparer.Ordinal);
            int warnings = 0;

            void Warn(string message)
            {
                warnings++;
                Debug.LogWarning($"Localization: {message}", table);
            }

            if (Resources.Load<LocalizationTable>(LocalizationTable.ResourceName) != table)
                Warn($"Đặt bảng đang dùng tại Resources/{LocalizationTable.ResourceName}.asset.");

            foreach (LocalizationTable.Language column in table.languages)
            {
                if (column == null || column.language == SystemLanguage.Unknown)
                {
                    Warn("Có mục chưa chọn ngôn ngữ.");
                    continue;
                }

                var keys = new HashSet<string>(StringComparer.Ordinal);
                if (!byLanguage.TryAdd(column.language, keys))
                {
                    Warn($"Ngôn ngữ bị lặp: {column.language}.");
                    continue;
                }

                if (column.entries.Length == 0) Warn($"{column.language} chưa có bản dịch.");
                foreach (LocalizationTable.Entry entry in column.entries)
                {
                    if (string.IsNullOrWhiteSpace(entry.key))
                    {
                        Warn($"{column.language} có key trống.");
                        continue;
                    }
                    if (entry.key != entry.key.Trim()) Warn($"Key '{entry.key}' có khoảng trắng ở đầu hoặc cuối.");
                    if (!keys.Add(entry.key)) Warn($"{column.language} lặp key '{entry.key}'.");
                    if (string.IsNullOrWhiteSpace(entry.text)) Warn($"{column.language} thiếu nội dung cho '{entry.key}'.");
                    allKeys.Add(entry.key);
                }
            }

            if (!byLanguage.ContainsKey(table.defaultLanguage))
                Warn($"Chưa có bảng cho ngôn ngữ mặc định {table.defaultLanguage}.");

            foreach (var language in byLanguage)
            {
                foreach (string key in allKeys)
                {
                    if (!language.Value.Contains(key)) Warn($"{language.Key} thiếu key '{key}'.");
                }
            }

            if (warnings == 0) Debug.Log("Localization: bảng dịch hợp lệ.", table);
        }
    }
}
