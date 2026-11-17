using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace FrameWork.Editor
{
    /// <summary>Chỉ cộng mỗi GC.Alloc một lần; trung bình tính cả frame không cấp phát.</summary>
    internal sealed class AllocationReportData
    {
        internal sealed class Row
        {
            internal string Caller;
            internal string Thread;
            internal string Stack;
            internal string Source;
            internal int Line;
            internal bool HasStack;
            internal long Bytes;
            internal long Calls;
            internal int ActiveFrames;
            internal long PeakFrameBytes;
            internal long UnknownSizes;
            private int lastFrame = int.MinValue;
            private long frameBytes;

            internal void Add(int frame, long? bytes)
            {
                if (lastFrame != frame) { lastFrame = frame; frameBytes = 0; ActiveFrames++; }
                Calls++;
                if (bytes.HasValue)
                {
                    Bytes += bytes.Value; frameBytes += bytes.Value;
                    PeakFrameBytes = Math.Max(PeakFrameBytes, frameBytes);
                }
                else UnknownSizes++;
            }
        }

        internal readonly List<Row> Rows = new List<Row>();
        private readonly Dictionary<string, Row> lookup = new Dictionary<string, Row>(StringComparer.Ordinal);
        internal int Frames;
        internal int SkippedFrames;
        internal long Calls;
        internal long Bytes;
        internal long MissingStacks;
        internal long UnknownSizes;

        internal void Add(int frame, string thread, string caller, string stack, string source, int line, bool hasStack, long? bytes)
        {
            if (bytes < 0) bytes = null;
            string key = thread + "\n" + (hasStack ? "stack\n" : "context\n") + stack;
            if (!lookup.TryGetValue(key, out var row))
            {
                row = new Row { Thread = thread, Caller = caller, Stack = stack, Source = source, Line = line, HasStack = hasStack };
                lookup.Add(key, row); Rows.Add(row);
            }
            row.Add(frame, bytes); Calls++;
            if (bytes.HasValue) Bytes += bytes.Value; else UnknownSizes++;
            if (!hasStack) MissingStacks++;
        }

        internal double BytesPerFrame(Row row) => Frames == 0 ? 0 : (double)row.Bytes / Frames;
        internal double CallsPerFrame(Row row) => Frames == 0 ? 0 : (double)row.Calls / Frames;

        internal static string LocalSource(string source)
        {
            if (string.IsNullOrEmpty(source)) return null;
            string normalized = source.Replace('\\', '/');
            if (normalized.StartsWith("Assets/", StringComparison.Ordinal) || normalized.StartsWith("Packages/", StringComparison.Ordinal))
                return File.Exists(normalized) ? normalized : null;
            foreach (string root in new[] { "/Assets/", "/Packages/" })
            {
                int index = normalized.IndexOf(root, StringComparison.Ordinal);
                if (index >= 0)
                {
                    string relative = normalized.Substring(index + 1);
                    if (File.Exists(relative)) return relative;
                }
            }
            return File.Exists(normalized) && normalized.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ? normalized : null;
        }

        internal string Csv(IEnumerable<Row> rows)
        {
            var text = new StringBuilder("Caller,Thread,TotalBytes,Calls,AnalyzedFrames,BytesPerFrame,CallsPerFrame,ActiveFrames,PeakFrameBytes,HasCallStack,UnknownSizeCalls,Source,Line,Stack\n");
            foreach (var row in rows)
            {
                text.Append(Quote(row.Caller)).Append(',').Append(Quote(row.Thread)).Append(',').Append(row.Bytes).Append(',').Append(row.Calls).Append(',')
                    .Append(Frames).Append(',').Append(BytesPerFrame(row).ToString("F3", CultureInfo.InvariantCulture)).Append(',')
                    .Append(CallsPerFrame(row).ToString("F3", CultureInfo.InvariantCulture)).Append(',').Append(row.ActiveFrames).Append(',')
                    .Append(row.PeakFrameBytes).Append(',').Append(row.HasStack).Append(',').Append(row.UnknownSizes).Append(',')
                    .Append(Quote(row.Source)).Append(',').Append(row.Line).Append(',').Append(Quote(row.Stack)).Append('\n');
            }
            return text.ToString();
        }

        private static string Quote(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    }
}
