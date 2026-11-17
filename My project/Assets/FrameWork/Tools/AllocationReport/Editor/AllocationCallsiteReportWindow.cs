using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;

namespace FrameWork.Editor
{
    /// <summary>Phân tích capture đã dừng; không tự ghi Profiler hoặc chạy trong bản build.</summary>
    public sealed class AllocationCallsiteReportWindow : EditorWindow
    {
        [SerializeField] private int firstFrame;
        [SerializeField] private int lastFrame;
        [SerializeField] private int latestFrames = 120;
        [SerializeField] private bool allThreads;
        [SerializeField] private bool projectOnly;
        [SerializeField] private string search = "";
        [SerializeField] private int sort;
        [SerializeField] private bool advanced;
        private AllocationReportReader reader;
        private AllocationReportData data = new AllocationReportData();
        private readonly List<AllocationReportData.Row> filtered = new List<AllocationReportData.Row>();
        private AllocationReportData.Row selected;
        private bool dirty = true;
        private bool ownsCallStacks;
        private bool previousCallStacks;
        private string status = "Ghi một capture trong Unity Profiler, dừng Record rồi Analyze Range.";
        private Vector2 scroll;
        private Vector2 detailScroll;

        [MenuItem("Tools/FrameWork/Allocation Callsite Report", priority = 260)]
        public static void Open() => GetWindow<AllocationCallsiteReportWindow>("Allocation Report");

        private void OnEnable()
        {
            minSize = new Vector2(860, 560);
            EditorApplication.update += Tick;
            ProfilerDriver.profileCleared += CaptureChanged;
            ProfilerDriver.profileLoaded += CaptureChanged;
            UseLatest();
        }

        private void OnDisable()
        {
            Stop(); RestoreCallStacks();
            EditorApplication.update -= Tick;
            ProfilerDriver.profileCleared -= CaptureChanged;
            ProfilerDriver.profileLoaded -= CaptureChanged;
        }

        private void CaptureChanged()
        {
            Stop(); data = new AllocationReportData(); selected = null; dirty = true;
            UseLatest(); status = "Capture đã thay đổi. Bấm Analyze Range để đọc dữ liệu mới.";
            Repaint();
        }

        private void RestoreCallStacks()
        {
            if (!ownsCallStacks) return;
            if (Profiler.enableAllocationCallstacks) Profiler.enableAllocationCallstacks = previousCallStacks;
            ownsCallStacks = false;
        }

        private void UseLatest()
        {
            int first = ProfilerDriver.firstFrameIndex;
            int last = ProfilerDriver.lastFrameIndex;
            firstFrame = first < 0 ? 0 : Math.Max(first, last - Math.Max(1, latestFrames) + 1);
            lastFrame = Math.Max(0, last);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Allocation Callsite Report", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1. Bật GC.Alloc Call Stacks và Record trong Profiler. 2. Chạy đoạn gameplay cần đo. 3. Dừng Record rồi Analyze Range. Không cần Deep Profile. Tool chỉ đọc capture; không tự bật Record.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open Profiler")) EditorApplication.ExecuteMenuItem("Window/Analysis/Profiler");
                using (new EditorGUI.DisabledScope(Profiler.enableAllocationCallstacks))
                    if (GUILayout.Button("Enable Local Call Stacks"))
                    {
                        previousCallStacks = Profiler.enableAllocationCallstacks;
                        Profiler.enableAllocationCallstacks = true; ownsCallStacks = true;
                    }
                using (new EditorGUI.DisabledScope(!ownsCallStacks))
                    if (GUILayout.Button("Restore Call Stacks")) RestoreCallStacks();
            }
            EditorGUILayout.LabelField("Nút Call Stacks chỉ cấu hình Editor/local. Nếu đo Player, bật GC.Alloc Call Stacks trong Profiler cho Player đã kết nối. Khi đóng tool, thiết lập local do tool bật sẽ được khôi phục.", EditorStyles.wordWrappedMiniLabel);
            advanced = EditorGUILayout.Foldout(advanced, "Advanced", true);
            if (advanced)
            using (new EditorGUI.DisabledScope(reader != null))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    firstFrame = EditorGUILayout.IntField("First Index", firstFrame);
                    lastFrame = EditorGUILayout.IntField("Last Index", lastFrame);
                    allThreads = EditorGUILayout.ToggleLeft("All Threads", allThreads, GUILayout.Width(100));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    latestFrames = Math.Max(1, EditorGUILayout.IntField("Latest Frames", latestFrames));
                    if (GUILayout.Button("Use Latest Frames")) UseLatest();
                }
            }
            int availableFirst = ProfilerDriver.firstFrameIndex;
            int availableLast = ProfilerDriver.lastFrameIndex;
            if (advanced) EditorGUILayout.LabelField($"Capture hiện có index {availableFirst}…{availableLast}. Index API có thể lệch 1 so với số hiển thị trong Profiler. Tắt All Threads để chỉ đọc thread index 0.", EditorStyles.wordWrappedMiniLabel);
            if (ProfilerDriver.enabled) EditorGUILayout.HelpBox("Profiler còn đang Record. Hãy dừng Record trước khi phân tích để tránh ghi cả allocation do chính tool tạo ra.", MessageType.Warning);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(availableFirst < 0 || ProfilerDriver.enabled || reader != null))
                    if (GUILayout.Button("Analyze Latest 120 Frames", GUILayout.Height(25)))
                    {
                        latestFrames = 120; UseLatest(); Begin();
                    }
                bool validRange = availableFirst >= 0 && firstFrame >= availableFirst && lastFrame <= availableLast && lastFrame >= firstFrame;
                if (advanced)
                using (new EditorGUI.DisabledScope(!validRange || ProfilerDriver.enabled || reader != null))
                    if (GUILayout.Button("Analyze Range", GUILayout.Height(25))) Begin();
                using (new EditorGUI.DisabledScope(reader == null))
                    if (GUILayout.Button("Cancel", GUILayout.Height(25), GUILayout.Width(80))) { Stop(); status = "Đã hủy; số liệu hiện tại chỉ là một phần capture."; }
            }
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            if (reader != null)
                EditorGUI.ProgressBar(GUILayoutUtility.GetRect(1, 18, GUILayout.ExpandWidth(true)),
                    (float)(reader.Frame - firstFrame) / Math.Max(1, lastFrame - firstFrame + 1), "Frame index: " + reader.Frame);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                search = EditorGUILayout.TextField("Filter", search);
                projectOnly = EditorGUILayout.ToggleLeft("Project Code Only", projectOnly, GUILayout.Width(140));
                sort = EditorGUILayout.Popup(sort, new[] { "Total Bytes ↓", "Calls ↓", "Peak Frame Bytes ↓" }, GUILayout.Width(160));
                if (EditorGUI.EndChangeCheck()) dirty = true;
            }
            UpdateFilter();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{data.Frames} frame · {data.Calls:N0} allocation · {EditorUtility.FormatBytes(data.Bytes)} · {filtered.Count}/{data.Rows.Count} nhóm", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(filtered.Count == 0))
                    if (GUILayout.Button("Copy CSV", GUILayout.Width(90))) EditorGUIUtility.systemCopyBuffer = data.Csv(filtered);
            }
            if (data.MissingStacks > 0 || data.UnknownSizes > 0 || data.SkippedFrames > 0)
                EditorGUILayout.HelpBox($"{data.MissingStacks:N0} allocation không có call stack: chỉ hiển thị đường dẫn sample, không khẳng định dòng code. " +
                    $"{data.UnknownSizes:N0} allocation thiếu kích thước không cộng vào byte. {data.SkippedFrames} frame không đọc được.", MessageType.Warning);
            DrawRows();
            DrawDetails();
        }

        private void Begin()
        {
            Stop(); reader = new AllocationReportReader(firstFrame, lastFrame, allThreads);
            data = reader.Data; selected = null; dirty = true; scroll = Vector2.zero;
            status = "Đang phân tích GC.Alloc theo từng đợt...";
        }

        private void Stop() { reader?.Dispose(); reader = null; dirty = true; }

        private void Tick()
        {
            if (reader == null) return;
            if (ProfilerDriver.enabled)
            {
                Stop(); status = "Đã dừng vì Profiler bắt đầu ghi lại. Kết quả chưa đầy đủ."; Repaint(); return;
            }
            try
            {
                reader.Step(); dirty = true;
                if (reader.Done)
                {
                    Stop();
                    status = data.Calls == 0 ? "Không thấy GC.Alloc trong khoảng đã chọn. Kiểm tra capture CPU, thread và khoảng frame." :
                        $"Đã phân tích {data.Frames} frame. Bytes/Frame và Calls/Frame tính cả frame không có allocation của nhóm.";
                }
            }
            catch (Exception exception)
            {
                Stop(); status = "Không đọc tiếp được capture: " + exception.Message + ". Hãy kiểm tra dữ liệu Profiler và thử lại.";
                UnityEngine.Debug.LogException(exception);
            }
            Repaint();
        }

        private void UpdateFilter()
        {
            if (!dirty) return;
            dirty = false; filtered.Clear();
            var rows = data.Rows.Where(row => (!projectOnly || IsProject(row.Source)) &&
                (string.IsNullOrWhiteSpace(search) || (row.Caller + "\n" + row.Thread + "\n" + row.Stack).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0));
            filtered.AddRange(sort == 1 ? rows.OrderByDescending(row => row.Calls) : sort == 2 ? rows.OrderByDescending(row => row.PeakFrameBytes) : rows.OrderByDescending(row => row.Bytes));
        }

        private static bool IsProject(string source)
        {
            string path = (source ?? "").Replace('\\', '/');
            return path.StartsWith("Assets/", StringComparison.Ordinal) || path.Contains("/Assets/");
        }

        private void DrawRows()
        {
            const float rowHeight = 43;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Caller / Thread"); GUILayout.FlexibleSpace();
                foreach (string label in new[] { "Total Bytes", "Calls", "Bytes/Frame", "Calls/Frame" }) GUILayout.Label(label, GUILayout.Width(100));
            }
            var area = GUILayoutUtility.GetRect(1, 10000, 60, 10000, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            float width = Mathf.Max(1, area.width - 22);
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, width, filtered.Count * rowHeight));
            int first = Mathf.Max(0, (int)(scroll.y / rowHeight));
            int last = Math.Min(filtered.Count, first + Mathf.CeilToInt(area.height / rowHeight) + 1);
            for (int index = first; index < last; index++)
            {
                var row = filtered[index]; float y = index * rowHeight;
                if (GUI.Button(new Rect(0, y, width, rowHeight - 2), GUIContent.none, selected == row ? EditorStyles.selectionRect : EditorStyles.helpBox)) selected = row;
                GUI.Label(new Rect(5, y + 2, width - 425, 18), new GUIContent(row.Caller, row.Caller), EditorStyles.boldLabel);
                GUI.Label(new Rect(5, y + 21, width - 10, 18), new GUIContent((row.HasStack ? "" : "[No Call Stack] ") + row.Thread, row.Source), EditorStyles.miniLabel);
                GUI.Label(new Rect(width - 415, y + 2, 100, 18), EditorUtility.FormatBytes(row.Bytes));
                GUI.Label(new Rect(width - 310, y + 2, 100, 18), row.Calls.ToString("N0"));
                GUI.Label(new Rect(width - 205, y + 2, 100, 18), data.BytesPerFrame(row).ToString("F1", CultureInfo.InvariantCulture) + " B");
                GUI.Label(new Rect(width - 100, y + 2, 100, 18), data.CallsPerFrame(row).ToString("F2", CultureInfo.InvariantCulture));
            }
            GUI.EndScrollView();
        }

        private void DrawDetails()
        {
            if (selected == null) { EditorGUILayout.HelpBox("Chọn một dòng để xem call stack và mở code khi capture có thông tin source.", MessageType.None); return; }
            EditorGUILayout.LabelField($"Xuất hiện ở {selected.ActiveFrames} frame · Peak/frame: {EditorUtility.FormatBytes(selected.PeakFrameBytes)}", EditorStyles.miniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                string path = AllocationReportData.LocalSource(selected.Source);
                using (new EditorGUI.DisabledScope(path == null))
                    if (GUILayout.Button("Open Code")) InternalEditorUtility.OpenFileAtLineExternal(System.IO.Path.GetFullPath(path), Math.Max(1, selected.Line));
                if (GUILayout.Button("Copy Stack")) EditorGUIUtility.systemCopyBuffer = selected.Stack;
            }
            EditorGUILayout.LabelField((selected.Source ?? "Capture không có vị trí source.") + (selected.Line > 0 ? ":" + selected.Line : ""), EditorStyles.wordWrappedMiniLabel);
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll, GUILayout.Height(105));
            EditorGUILayout.TextArea(selected.Stack.Length > 20000 ? selected.Stack.Substring(0, 20000) + "\n... Copy Stack để lấy đầy đủ." : selected.Stack, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
        }
    }
}
