using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace FrameWork.Editor
{
    /// <summary>Phân biệt dung lượng file gốc và bộ nhớ Editor báo cáo; không suy đoán dung lượng build.</summary>
    public sealed class AssetSizeViewerWindow : EditorWindow
    {
        internal sealed class Item
        {
            internal string Path;
            internal string Kind;
            internal long SourceBytes;
            internal long MemoryBytes = -1;
        }

        [SerializeField] private DefaultAsset folder;
        [SerializeField] private string search = "";
        [SerializeField] private int kind;
        [SerializeField] private int sort;
        private static readonly string[] Kinds = { "All", "Texture", "Audio", "Model / Mesh", "Other" };
        private readonly List<Item> items = new List<Item>();
        private readonly List<Item> filtered = new List<Item>();
        private string[] paths;
        private Item[] memoryQueue;
        private int cursor;
        private int failures;
        private bool scanning;
        private bool measuring;
        private static readonly string[] SortOptions = { "Source Size ↓", "Editor Memory ↓", "Name A–Z" };
        private long sourceTotal, memoryTotal;
        private bool dirty = true;
        private string status = "Bấm Scan để thống kê file gốc trong Assets hoặc thư mục đã chọn.";
        private Vector2 scroll;

        [MenuItem("Tools/FrameWork/Asset Size Viewer", priority = 250)]
        public static void Open() => GetWindow<AssetSizeViewerWindow>("Asset Size Viewer");

        public static void OpenFor(UnityEngine.Object asset)
        {
            var window = GetWindow<AssetSizeViewerWindow>("Asset Size Viewer");
            string path = AssetDatabase.GetAssetPath(asset);
            string directory = AssetDatabase.IsValidFolder(path) ? path : Path.GetDirectoryName(path)?.Replace('\\', '/');
            window.folder = string.IsNullOrEmpty(directory) ? null : AssetDatabase.LoadAssetAtPath<DefaultAsset>(directory);
            window.search = AssetDatabase.IsValidFolder(path) ? "" : path;
            window.kind = window.sort = 0; window.Show();
            if (window.FolderValid()) window.StartScan();
        }

        private void OnEnable()
        {
            minSize = new Vector2(700, 420);
            EditorApplication.update += Tick;
            EditorApplication.projectChanged += Invalidate;
        }

        private void OnDisable()
        {
            Stop();
            EditorApplication.update -= Tick;
            EditorApplication.projectChanged -= Invalidate;
        }

        private void Stop() { scanning = measuring = false; paths = null; memoryQueue = null; }

        private void Invalidate()
        {
            Stop(); items.Clear(); dirty = true;
            status = "Project vừa thay đổi. Hãy Scan lại để cập nhật dung lượng.";
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Asset Size Viewer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Source Size là dung lượng file gốc trên ổ đĩa. Editor Memory là bộ nhớ hiện tại Unity báo cáo cho texture, mesh và audio; không phải dung lượng tải về hay bộ nhớ chính xác trên thiết bị.", MessageType.Info);
            using (new EditorGUI.DisabledScope(scanning || measuring))
            {
                folder = (DefaultAsset)EditorGUILayout.ObjectField("Folder (optional)", folder, typeof(DefaultAsset), false);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!FolderValid() || EditorApplication.isCompiling || EditorApplication.isUpdating))
                        if (GUILayout.Button("Scan")) StartScan();
                    if (GUILayout.Button("Use Selected Folder"))
                    {
                        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
                        if (AssetDatabase.IsValidFolder(path) && (path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal)))
                            folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path);
                        else status = "Chọn một thư mục trong Assets để dùng chức năng này.";
                    }
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                search = EditorGUILayout.TextField("Filter", search);
                kind = EditorGUILayout.Popup(kind, Kinds, GUILayout.Width(125));
                sort = EditorGUILayout.Popup(sort, SortOptions, GUILayout.Width(145));
                if (EditorGUI.EndChangeCheck()) dirty = true;
            }
            UpdateFilter();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(scanning || measuring || filtered.Count == 0))
                    if (GUILayout.Button("Measure Filtered Memory"))
                    {
                        memoryQueue = filtered.ToArray(); cursor = failures = 0; measuring = true;
                        status = "Đang tải các asset phù hợp để đo bộ nhớ Editor. Có thể bấm Cancel.";
                    }
                using (new EditorGUI.DisabledScope(!scanning && !measuring))
                    if (GUILayout.Button("Cancel", GUILayout.Width(70))) { Stop(); status = "Đã hủy; kết quả có thể chưa đầy đủ."; }
                using (new EditorGUI.DisabledScope(filtered.Count == 0))
                    if (GUILayout.Button("Copy CSV", GUILayout.Width(85))) EditorGUIUtility.systemCopyBuffer = Csv(filtered);
            }
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            if (scanning || measuring)
            {
                int total = scanning ? paths.Length : memoryQueue.Length;
                EditorGUI.ProgressBar(GUILayoutUtility.GetRect(1, 18, GUILayout.ExpandWidth(true)), total == 0 ? 1 : (float)cursor / total, $"{cursor}/{total}");
            }
            EditorGUILayout.LabelField($"{filtered.Count}/{items.Count} file · Source: {Format(sourceTotal)} · Editor Memory đã đo: {Format(memoryTotal)}", EditorStyles.miniLabel);
            DrawRows();
            EditorGUILayout.HelpBox("Scan không tải toàn bộ asset. Measure Filtered Memory mới tải asset và có thể tăng RAM của Editor. Dấu — nghĩa là chưa đo hoặc loại asset không hỗ trợ. Model có thể chứa nhiều mesh/texture; file build có nén và phụ thuộc nền tảng nên không suy ra từ các số này.", MessageType.None);
        }

        private bool FolderValid()
        {
            if (folder == null) return true;
            string path = AssetDatabase.GetAssetPath(folder);
            return AssetDatabase.IsValidFolder(path) && (path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal));
        }

        private void StartScan()
        {
            if (!FolderValid()) return;
            string root = folder == null ? "Assets" : AssetDatabase.GetAssetPath(folder);
            paths = CandidatePaths(root); items.Clear(); cursor = failures = 0;
            scanning = true; dirty = true; scroll = Vector2.zero;
            status = "Đang đọc dung lượng file gốc; không tính file .meta hoặc package.";
        }

        internal static string[] CandidatePaths(string root) => AssetDatabase.GetAllAssetPaths().Where(path =>
            (path == root || path.StartsWith(root + "/", StringComparison.Ordinal)) &&
            !AssetDatabase.IsValidFolder(path) && !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)).ToArray();

        internal static Item ReadItem(string path)
        {
            var type = AssetDatabase.GetMainAssetTypeAtPath(path);
            string category = type != null && typeof(Texture).IsAssignableFrom(type) ? "Texture" :
                type == typeof(AudioClip) ? "Audio" : AssetImporter.GetAtPath(path) is ModelImporter || type == typeof(Mesh) ? "Model / Mesh" : "Other";
            return new Item { Path = path, Kind = category, SourceBytes = new FileInfo(Path.GetFullPath(path)).Length };
        }

        internal static long Measure(string path)
        {
            long size = 0; bool supported = false;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Texture || asset is Mesh || asset is AudioClip)
                {
                    supported = true;
                    size += Profiler.GetRuntimeMemorySizeLong(asset);
                }
            return supported ? size : -1;
        }

        private void Tick()
        {
            if ((!scanning && !measuring) || EditorApplication.isUpdating || EditorApplication.isCompiling) return;
            int total = scanning ? paths.Length : memoryQueue.Length;
            var timer = Stopwatch.StartNew();
            while (cursor < total && timer.ElapsedMilliseconds < 8)
            {
                string path = scanning ? paths[cursor] : memoryQueue[cursor].Path;
                try
                {
                    if (scanning) items.Add(ReadItem(path));
                    else memoryQueue[cursor].MemoryBytes = Measure(path);
                }
                catch (Exception exception) { failures++; UnityEngine.Debug.LogWarning($"Không đọc được {path}: {exception.Message}"); }
                cursor++; dirty = true;
            }
            if (cursor == total)
            {
                status = (scanning ? $"Đã thống kê {items.Count} file." : $"Đã đo bộ nhớ cho {total} file; loại không hỗ trợ hiển thị —.") +
                    (failures == 0 ? "" : $" Có {failures} file không đọc được; xem Console.");
                Stop();
            }
            Repaint();
        }

        private void UpdateFilter()
        {
            if (!dirty) return;
            dirty = false; filtered.Clear();
            var query = items.Where(item => (kind == 0 || item.Kind == Kinds[kind]) &&
                (string.IsNullOrWhiteSpace(search) || item.Path.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0));
            filtered.AddRange(sort == 0 ? query.OrderByDescending(item => item.SourceBytes).ThenBy(item => item.Path) :
                sort == 1 ? query.OrderByDescending(item => item.MemoryBytes).ThenBy(item => item.Path) : query.OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase));
            sourceTotal = memoryTotal = 0;
            foreach (var item in filtered)
            {
                sourceTotal += item.SourceBytes;
                if (item.MemoryBytes >= 0) memoryTotal += item.MemoryBytes;
            }
        }

        internal static string Format(long bytes) => bytes < 0 ? "—" : EditorUtility.FormatBytes(bytes);

        internal static string Csv(IEnumerable<Item> rows)
        {
            var text = new StringBuilder("Path,Type,SourceBytes,EditorMemoryBytes\n");
            foreach (var row in rows)
                text.Append('"').Append(row.Path.Replace("\"", "\"\"")).Append("\",").Append(row.Kind).Append(',')
                    .Append(row.SourceBytes).Append(',').Append(row.MemoryBytes < 0 ? "" : row.MemoryBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            return text.ToString();
        }

        private void DrawRows()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Asset / Path"); GUILayout.FlexibleSpace();
                GUILayout.Label("Source Size", GUILayout.Width(90)); GUILayout.Label("Editor Memory", GUILayout.Width(100)); GUILayout.Space(120);
            }
            const float height = 42;
            var area = GUILayoutUtility.GetRect(1, 10000, 80, 10000, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            float width = Mathf.Max(1, area.width - 22);
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, width, filtered.Count * height));
            int first = Mathf.Max(0, (int)(scroll.y / height));
            int last = Mathf.Min(filtered.Count, first + Mathf.CeilToInt(area.height / height) + 1);
            for (int index = first; index < last; index++)
            {
                var item = filtered[index]; float y = index * height;
                GUI.Box(new Rect(0, y, width, height - 2), GUIContent.none, EditorStyles.helpBox);
                GUI.Label(new Rect(5, y + 2, width - 325, 18), new GUIContent(Path.GetFileName(item.Path) + " · " + item.Kind, item.Path), EditorStyles.boldLabel);
                GUI.Label(new Rect(5, y + 21, width - 10, 18), new GUIContent(item.Path, item.Path), EditorStyles.miniLabel);
                GUI.Label(new Rect(width - 320, y + 2, 90, 18), Format(item.SourceBytes));
                GUI.Label(new Rect(width - 225, y + 2, 95, 18), Format(item.MemoryBytes));
                if (GUI.Button(new Rect(width - 125, y + 2, 60, 18), "Select"))
                {
                    Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(item.Path);
                    EditorGUIUtility.PingObject(Selection.activeObject);
                }
                if (GUI.Button(new Rect(width - 60, y + 2, 55, 18), "Open")) AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(item.Path));
            }
            GUI.EndScrollView();
        }
    }
}
