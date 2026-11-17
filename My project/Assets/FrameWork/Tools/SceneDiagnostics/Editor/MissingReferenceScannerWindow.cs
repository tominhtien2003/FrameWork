using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Editor
{
    /// <summary>Chỉ báo reference bị mất và script không tải được; không coi field chưa gán là lỗi.</summary>
    public sealed class MissingReferenceScannerWindow : EditorWindow
    {
        internal sealed class Issue
        {
            internal GameObject Owner;
            internal string Path;
            internal string Component;
            internal string Property;
            internal bool MissingScript;
            internal Component ComponentReference;
            internal string Description => $"{Path} · {Component} · {Property}";
        }

        [SerializeField] private bool includeInactive = true;
        [SerializeField] private GameObject scopeRoot;
        [SerializeField] private string search = "";
        [SerializeField] private int filter;
        private readonly List<Issue> issues = new List<Issue>();
        private readonly List<Issue> visible = new List<Issue>();
        private GameObject[] objects;
        private Scene scene;
        private int cursor;
        private int failed;
        private bool scanning;
        private bool filterDirty = true;
        private Vector2 scroll;
        private string status = "Bấm Scan để kiểm tra scene đang active. Không cần lưu scene.";
        private const float RowHeight = 48;

        [MenuItem("Tools/FrameWork/Missing Reference Scanner", priority = 240)]
        public static void Open() => GetWindow<MissingReferenceScannerWindow>("Missing References");

        public static void OpenFor(GameObject root)
        {
            var window = GetWindow<MissingReferenceScannerWindow>("Missing References");
            window.Invalidate();
            window.scopeRoot = root; window.Show();
            window.Begin();
        }

        private void OnEnable()
        {
            minSize = new Vector2(610, 360);
            EditorApplication.update += UpdateScan;
            EditorApplication.projectChanged += Invalidate;
            Undo.undoRedoPerformed += Invalidate;
        }

        private void OnDisable()
        {
            Stop();
            EditorApplication.update -= UpdateScan;
            EditorApplication.projectChanged -= Invalidate;
            Undo.undoRedoPerformed -= Invalidate;
        }

        private void Stop() { scanning = false; objects = null; }

        private void Invalidate()
        {
            Stop(); issues.Clear(); filterDirty = true;
            status = "Dữ liệu đã thay đổi. Bấm Scan để kiểm tra lại.";
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Missing Reference Scanner", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Chỉ quét scene đang active. Missing Script là component mất script; Missing Reference là field từng được gán nhưng đối tượng không còn tồn tại. Field để trống không bị coi là lỗi.", MessageType.Info);
            EditorGUILayout.LabelField("Active Scene", SceneManager.GetActiveScene().name);
            using (new EditorGUI.DisabledScope(scanning))
            {
                EditorGUI.BeginChangeCheck();
                scopeRoot = (GameObject)EditorGUILayout.ObjectField("Root (optional)", scopeRoot, typeof(GameObject), true);
                if (EditorGUI.EndChangeCheck()) Invalidate();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(scanning))
                {
                    includeInactive = EditorGUILayout.ToggleLeft("Include Inactive", includeInactive, GUILayout.Width(140));
                    using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || EditorApplication.isUpdating))
                        if (GUILayout.Button("Scan")) Begin();
                }
                using (new EditorGUI.DisabledScope(!scanning))
                    if (GUILayout.Button("Cancel", GUILayout.Width(75))) { Stop(); status = "Đã hủy; kết quả hiện tại chưa đầy đủ."; }
                if (GUILayout.Button("Clear", GUILayout.Width(65))) { Stop(); issues.Clear(); filterDirty = true; status = "Đã xóa kết quả."; }
            }
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            if (scanning)
                EditorGUI.ProgressBar(GUILayoutUtility.GetRect(1, 18, GUILayout.ExpandWidth(true)),
                    objects.Length == 0 ? 1 : (float)cursor / objects.Length, $"{cursor}/{objects.Length}");
            EditorGUI.BeginChangeCheck();
            filter = GUILayout.Toolbar(filter, new[] { "All", "Missing Script", "Missing Reference" });
            search = EditorGUILayout.TextField("Filter Results", search);
            if (EditorGUI.EndChangeCheck()) filterDirty = true;
            UpdateFilter();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{visible.Count}/{issues.Count} kết quả", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(visible.Count == 0))
                    if (GUILayout.Button("Copy Results", GUILayout.Width(110)))
                        EditorGUIUtility.systemCopyBuffer = string.Join("\n", visible.Select(issue =>
                            (issue.MissingScript ? "Missing Script: " : "Missing Reference: ") + issue.Description));
            }
            DrawResults();
            EditorGUILayout.HelpBox("Tool chỉ đọc dữ liệu, không tự xóa component hay gán lại reference. Sau khi sửa field trong Inspector, hãy Scan lại.", MessageType.None);
        }

        private void Begin()
        {
            scene = SceneManager.GetActiveScene();
            if (scopeRoot != null && (scopeRoot.scene != scene || EditorUtility.IsPersistent(scopeRoot)))
            {
                status = "Root phải thuộc scene đang active. Bỏ trống Root để quét toàn scene.";
                return;
            }
            objects = scopeRoot == null ? ToolEditorUtility.SceneObjects(scene, includeInactive) :
                scopeRoot.GetComponentsInChildren<Transform>(includeInactive).Select(item => item.gameObject)
                    .Where(item => includeInactive || item.activeInHierarchy).ToArray();
            issues.Clear(); cursor = failed = 0;
            scroll = Vector2.zero; filterDirty = true; scanning = true;
            status = "Đang kiểm tra script và reference serialize...";
        }

        private void UpdateScan()
        {
            if ((scanning || issues.Count > 0) && scene != SceneManager.GetActiveScene()) { Invalidate(); return; }
            if (!scanning || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var timer = Stopwatch.StartNew();
            while (cursor < objects.Length && timer.ElapsedMilliseconds < 8)
            {
                var gameObject = objects[cursor++];
                if (gameObject == null) continue;
                try { issues.AddRange(Inspect(gameObject)); filterDirty = true; }
                catch (Exception exception)
                {
                    failed++;
                    UnityEngine.Debug.LogWarning($"Không kiểm tra được {gameObject.name}: {exception.Message}", gameObject);
                }
            }
            if (cursor == objects.Length)
            {
                status = $"Đã kiểm tra {cursor} object; tìm thấy {issues.Count} lỗi." +
                    (failed == 0 ? "" : $" Bỏ qua {failed} object bị lỗi; xem Console.");
                Stop();
            }
            Repaint();
        }

        internal static List<Issue> Inspect(GameObject gameObject)
        {
            string path = ToolEditorUtility.HierarchyPath(gameObject);
            // Không đánh giá tính bắt buộc của field; chỉ nhận diện reference hỏng do Unity báo.
            return ToolEditorUtility.MissingReferences(gameObject).Select(issue => new Issue
            {
                Owner = issue.Owner, Path = path, Component = issue.Component,
                Property = issue.Property, MissingScript = issue.MissingScript, ComponentReference = issue.ComponentReference
            }).ToList();
        }
        private void UpdateFilter()
        {
            if (!filterDirty) return;
            filterDirty = false; visible.Clear();
            foreach (var issue in issues)
                if ((filter == 0 || filter == 1 && issue.MissingScript || filter == 2 && !issue.MissingScript) &&
                    (string.IsNullOrWhiteSpace(search) || issue.Description.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                    visible.Add(issue);
        }

        private void DrawResults()
        {
            var viewport = GUILayoutUtility.GetRect(1, 10000, 80, 10000, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            float width = Mathf.Max(1, viewport.width - 22);
            scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, width, visible.Count * RowHeight));
            int first = Mathf.Max(0, (int)(scroll.y / RowHeight));
            int last = Mathf.Min(visible.Count, first + Mathf.CeilToInt(viewport.height / RowHeight) + 1);
            for (int index = first; index < last; index++)
            {
                var issue = visible[index];
                float y = index * RowHeight;
                GUI.Box(new Rect(0, y, width, RowHeight - 3), GUIContent.none, EditorStyles.helpBox);
                GUI.Label(new Rect(5, y + 3, width - 135, 18),
                    (issue.MissingScript ? "Missing Script" : "Missing Reference") + " · " + issue.Component + " · " + issue.Property, EditorStyles.boldLabel);
                GUI.Label(new Rect(5, y + 23, width - 10, 18), new GUIContent(issue.Path, issue.Path), EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(issue.Owner == null))
                {
                    if (GUI.Button(new Rect(width - 125, y + 3, 60, 18), "Inspect"))
                        ToolEditorUtility.Inspect(issue.ComponentReference != null ? (UnityEngine.Object)issue.ComponentReference : issue.Owner, issue.Property);
                    if (GUI.Button(new Rect(width - 60, y + 3, 55, 18), "Frame")) ToolEditorUtility.Select(issue.Owner, true);
                }
            }
            GUI.EndScrollView();
        }
    }
}
