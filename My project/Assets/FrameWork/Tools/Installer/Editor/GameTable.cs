using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FrameWork.Installer
{
    [Serializable]
    public class GameTable
    {
        [Serializable]
        public class Row { public string[] cells = Array.Empty<string>(); }
        public string[] columns = { "id" };
        public Row[] rows = Array.Empty<Row>();

        public static GameTable Parse(string csv)
        {
            if (csv == null) throw new ArgumentNullException(nameof(csv));
            csv = csv.TrimStart('\uFEFF');
            if (csv.Length == 0) throw new FormatException("Missing CSV header");
            var records = new List<Row>();
            var cells = new List<string>();
            var field = new StringBuilder();
            bool quoted = false, closed = false;
            for (int i = 0; i <= csv.Length; i++)
            {
                bool end = i == csv.Length;
                if (end && quoted) throw new FormatException("Unclosed quoted field");
                if (end && cells.Count == 0 && field.Length == 0 && !closed) break;
                char c = end ? '\n' : csv[i];
                if (quoted)
                {
                    if (c != '"') field.Append(c);
                    else if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                    else { quoted = false; closed = true; }
                    continue;
                }
                if (c == ',' || c == '\n' || c == '\r')
                {
                    cells.Add(field.ToString());
                    field.Clear();
                    closed = false;
                    if (c == ',') continue;
                    if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++;
                    records.Add(new Row { cells = cells.ToArray() });
                    cells.Clear();
                }
                else if (closed) throw new FormatException("Unexpected character after closing quote");
                else if (c != '"') field.Append(c);
                else if (field.Length == 0) quoted = true;
                else throw new FormatException("Unexpected quote");
            }
            return new GameTable { columns = records[0].cells, rows = records.Skip(1).ToArray() };
        }

        public string Csv()
        {
            string Encode(string[] cells) => string.Join(",", cells.Select(value =>
                "\"" + (value ?? "").Replace("\"", "\"\"") + "\""));
            return string.Join("\r\n", new[] { Encode(columns) }.Concat(rows.Select(row => Encode(row.cells))));
        }

        public string[] Validate()
        {
            var errors = new List<string>();
            if (columns == null || columns.Length == 0 || !string.Equals(columns[0], "id", StringComparison.OrdinalIgnoreCase))
                return new[] { "First column must be id" };
            if (columns.Any(string.IsNullOrWhiteSpace) || columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != columns.Length)
                return new[] { "Empty or duplicate column" };
            if (rows == null) return new[] { "Missing rows" };
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var references = new List<(int row, string value)>();
            for (int i = 0; i < rows.Length; i++)
            {
                var cells = rows[i]?.cells;
                if (cells == null || cells.Length != columns.Length)
                {
                    errors.Add($"Row {i + 2}: wrong cell count");
                    continue;
                }
                string id = cells[0] ?? "";
                if (!Regex.IsMatch(id, @"\A[A-Za-z_][A-Za-z_0-9]*\z") || id == "GameIds")
                    errors.Add($"Row {i + 2}: invalid id {id}");
                else if (!ids.Add(id)) errors.Add($"Row {i + 2}: duplicate id {id}");
                for (int j = 1; j < columns.Length; j++)
                {
                    string value = cells[j];
                    if (columns[j].StartsWith("ref_", StringComparison.Ordinal) && !string.IsNullOrEmpty(value))
                        references.Add((i + 2, value));
                    if (columns[j].StartsWith("num_", StringComparison.Ordinal) &&
                        (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ||
                         double.IsNaN(n) || double.IsInfinity(n)))
                        errors.Add($"Row {i + 2}: invalid number {columns[j]}");
                }
            }
            foreach (var reference in references)
                if (!ids.Contains(reference.value)) errors.Add($"Row {reference.row}: missing reference {reference.value}");
            return errors.ToArray();
        }

        void RequireValid()
        {
            var errors = Validate();
            if (errors.Length != 0) throw new InvalidOperationException(string.Join("\n", errors));
        }

        public string GenerateIds()
        {
            RequireValid();
            var source = new StringBuilder("public static class GameIds\n{\n");
            foreach (var row in rows)
                source.AppendLine($"    public const string @{row.cells[0]} = \"{row.cells[0]}\";");
            return source.AppendLine("}").ToString();
        }

        public string[] Diff(GameTable other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            RequireValid();
            other.RequireValid();
            var changes = new List<string>();
            if (!columns.SequenceEqual(other.columns)) changes.Add("Columns changed");
            var before = rows.ToDictionary(row => row.cells[0]);
            var after = other.rows.ToDictionary(row => row.cells[0]);
            if (!rows.Select(row => row.cells[0]).Where(after.ContainsKey)
                .SequenceEqual(other.rows.Select(row => row.cells[0]).Where(before.ContainsKey)))
                changes.Add("Row order changed");
            foreach (var pair in before)
            {
                if (!after.TryGetValue(pair.Key, out var row)) changes.Add("Removed " + pair.Key);
                else if (!pair.Value.cells.SequenceEqual(row.cells)) changes.Add("Changed " + pair.Key);
            }
            foreach (var id in after.Keys.Except(before.Keys)) changes.Add("Added " + id);
            return changes.ToArray();
        }
    }
}
