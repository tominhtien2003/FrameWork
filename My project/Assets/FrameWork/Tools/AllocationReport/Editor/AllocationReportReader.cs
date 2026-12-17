using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace FrameWork.Editor
{
    /// <summary>Đọc từng sample theo ngân sách thời gian; mọi view native đều được Dispose khi dừng.</summary>
    internal sealed class AllocationReportReader : IDisposable
    {
        private struct Parent { internal int End; internal string Name; }
        private readonly int lastFrame;
        private readonly bool allThreads;
        private readonly List<ulong> addresses = new List<ulong>();
        private readonly Dictionary<ulong, FrameDataView.MethodInfo> symbols = new Dictionary<ulong, FrameDataView.MethodInfo>();
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();
        private readonly List<Parent> parents = new List<Parent>();
        private RawFrameDataView view;
        private int threadIndex;
        private readonly StringBuilder stack = new StringBuilder();
        private readonly Stopwatch timer = new Stopwatch();
        private string thread;
        private int sample;
        private int allocMarker;
        private bool countedFrame;
        internal int Frame { get; private set; }
        internal bool Done { get; private set; }
        internal AllocationReportData Data { get; } = new AllocationReportData();

        internal AllocationReportReader(int first, int last, bool allThreads)
        {
            if (first < 0 || last < first) throw new ArgumentException("Khoảng frame không hợp lệ.");
            Frame = first; lastFrame = last; this.allThreads = allThreads;
        }

        internal void Step(int milliseconds = 8)
        {
            if (Done) return;
            timer.Restart();
            int processed = 0;
            while (!Done && timer.ElapsedMilliseconds < milliseconds && processed < 10000)
            {
                if (view == null)
                {
                    view = ProfilerDriver.GetRawFrameDataView(Frame, threadIndex);
                    if (!view.valid)
                    {
                        if (!countedFrame) Data.SkippedFrames++;
                        NextFrame(); continue;
                    }
                    if (!countedFrame) { Data.Frames++; countedFrame = true; }
                    allocMarker = view.GetMarkerId("GC.Alloc");
                    thread = view.threadGroupName + "/" + view.threadName + " [" + view.threadId + "]";
                    sample = 0; parents.Clear(); symbols.Clear(); names.Clear();
                }
                if (sample >= view.sampleCount)
                {
                    view.Dispose(); view = null;
                    if (allThreads) threadIndex++; else NextFrame();
                    continue;
                }
                Process(sample++); processed++;
            }
        }

        private void NextFrame()
        {
            view?.Dispose(); view = null;
            int next = Frame >= lastFrame ? -1 : ProfilerDriver.GetNextFrameIndex(Frame);
            if (next <= Frame || next > lastFrame) { Done = true; return; }
            Frame = next; threadIndex = 0; countedFrame = false;
        }

        private string Name(int index)
        {
            int id = view.GetSampleMarkerId(index);
            if (!names.TryGetValue(id, out var name)) { name = view.GetSampleName(index) ?? "Không rõ sample"; names[id] = name; }
            return name;
        }

        private void Process(int index)
        {
            while (parents.Count > 0 && parents[parents.Count - 1].End < index) parents.RemoveAt(parents.Count - 1);
            bool allocation = view.GetSampleMarkerId(index) == allocMarker && allocMarker >= 0;
            if (allocation)
            {
                long? bytes = view.GetSampleMetadataCount(index) > 0 ? view.GetSampleMetadataAsLong(index, 0) : (long?)null;
                addresses.Clear(); view.GetSampleCallstack(index, addresses);
                stack.Clear();
                string caller = null, source = null;
                int line = 0;
                foreach (ulong address in addresses)
                {
                    if (!symbols.TryGetValue(address, out var method)) { method = view.ResolveMethodInfo(address); symbols[address] = method; }
                    string methodName = string.IsNullOrEmpty(method.methodName) ? "0x" + address.ToString("X") : method.methodName;
                    stack.Append(methodName);
                    if (!string.IsNullOrEmpty(method.sourceFileName)) stack.Append(" (").Append(method.sourceFileName).Append(':').Append(method.sourceFileLine).Append(')');
                    stack.Append('\n');
                    if (caller == null) caller = methodName;
                    // Ưu tiên frame code trong Assets, nhưng vẫn giữ nguyên toàn bộ stack để đối chiếu.
                    string normalized = (method.sourceFileName ?? "").Replace('\\', '/');
                    bool projectSource = normalized.StartsWith("Assets/", StringComparison.Ordinal) || normalized.Contains("/Assets/");
                    if (!string.IsNullOrEmpty(method.sourceFileName) && (source == null || projectSource && !IsProject(source)))
                    {
                        caller = methodName; source = method.sourceFileName; line = (int)method.sourceFileLine;
                    }
                }
                bool hasStack = addresses.Count > 0;
                if (!hasStack)
                {
                    foreach (var parent in parents) stack.Append(parent.Name).Append(" / ");
                    stack.Append("GC.Alloc");
                    caller = parents.Count == 0 ? "GC.Alloc (không có call stack)" : parents[parents.Count - 1].Name;
                }

                Data.Add(Frame, thread, caller, stack.ToString(), source, line, hasStack, bytes);
            }
            int descendants = view.GetSampleChildrenCountRecursive(index);
            if (descendants > 0) parents.Add(new Parent { End = index + descendants, Name = Name(index) });
        }

        private static bool IsProject(string path)
        {
            string normalized = path.Replace('\\', '/');
            return normalized.StartsWith("Assets/", StringComparison.Ordinal) || normalized.Contains("/Assets/");
        }

        public void Dispose() { view?.Dispose(); view = null; Done = true; }
    }
}
