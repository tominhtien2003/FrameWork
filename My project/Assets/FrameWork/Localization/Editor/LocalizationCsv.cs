using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    public static class LocalizationCsv
    {
        /// <summary>Replace translations only after validating all rows. Preserve existing fonts by language.</summary>
        public static void Import(LocalizationTable table, string csv)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));
            var rows = Parse(csv);
            if (rows.Count < 2 || rows[0].Count < 2 || !rows[0][0].Equals("key", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Expected key,English,Vietnamese and at least one translation row.");

            var columns = new LocalizationTable.Language[rows[0].Count - 1];
            var seen = new HashSet<SystemLanguage>();
            for (int i = 0; i < columns.Length; i++)
            {
                string name = rows[0][i + 1].Trim();
                if (!Enum.TryParse(name, true, out SystemLanguage language) || language == SystemLanguage.Unknown ||
                    !string.Equals(language.ToString(), name, StringComparison.OrdinalIgnoreCase) || !seen.Add(language))
                    throw new FormatException($"Invalid or duplicate language '{name}'.");
                var column = new LocalizationTable.Language
                {
                    language = language,
                    entries = new LocalizationTable.Entry[rows.Count - 1]
                };
                foreach (var old in table.languages)
                    if (old != null && old.language == language) column.font = old.font;
                columns[i] = column;
            }
            if (!seen.Contains(table.defaultLanguage)) throw new FormatException("Missing default language.");
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (int r = 1; r < rows.Count; r++)
            {
                var row = rows[r];
                string key = row[0].Trim();
                if (row.Count != columns.Length + 1 || key.Length == 0 || !keys.Add(key))
                    throw new FormatException($"Invalid row or duplicate key at row {r + 1}.");
                for (int i = 0; i < columns.Length; i++)
                    columns[i].entries[r - 1] = new LocalizationTable.Entry { key = key, text = row[i + 1] };
            }

            Undo.RecordObject(table, "Import Localization CSV");
            table.languages = columns;
            EditorUtility.SetDirty(table);
        }

        private static List<List<string>> Parse(string csv)
        {
            if (string.IsNullOrEmpty(csv)) throw new FormatException("Empty CSV.");
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            bool quoted = false, closed = false;
            for (int i = csv[0] == '\uFEFF' ? 1 : 0; i <= csv.Length; i++)
            {
                char c = i == csv.Length ? '\n' : csv[i];
                if (quoted)
                {
                    if (c != '"') field.Append(c);
                    else if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append(c); i++; }
                    else { quoted = false; closed = true; }
                    continue;
                }
                if (c == ',' || c == '\r' || c == '\n')
                {
                    if (c != ',' && row.Count == 0 && field.Length == 0 && !closed) continue;
                    row.Add(field.ToString());
                    field.Clear();
                    closed = false;
                    if (c == ',') continue;
                    rows.Add(row);
                    row = new List<string>();
                    continue;
                }
                if (closed || c == '"' && field.Length > 0) throw new FormatException($"Unexpected character at {i}.");
                if (c == '"') quoted = true;
                else field.Append(c);
            }
            if (quoted) throw new FormatException("Unterminated CSV field.");
            return rows;
        }
    }
}
