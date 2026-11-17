using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FrameWork.Editor
{
    /// <summary>Tìm tham chiếu serialize trong scene hoặc dependency giữa asset, không sửa dữ liệu khi quét.</summary>
    public sealed class ReferenceFinderWindow : EditorWindow
    {
        internal sealed class Result
        {
            internal string Path;
            internal bool Direct;
            internal Object Owner;
            internal string Property;
        }

        [SerializeField] private Object target;
        [SerializeField] private bool currentSceneOnly = true;
        [SerializeField] private bool includeIndirect = true;
        [SerializeField] private bool includeOtherAssets;
        [SerializeField] private string search = "";
        private readonly List<Result> results = new List<Result>();
        private readonly List<Result> visibleResults = new List<Result>();
        private string[] candidates;
        private Component[] sceneCandidates;
        private Object sceneTarget;
        private Scene scannedScene;
        private readonly Dictionary<string, string[]> dependencyCache = new Dictionary<string, string[]>();
        private string scanTarget;
        private int cursor;
        private int failures;
        private bool scanning;
        private bool filterDirty = true;
        private string status = "Chọn object hoặc asset để tìm tham chiếu trong scene đang active.";
        private Vector2 scroll;
        private const float RowHeight = 46f;

        [MenuItem("Tools/FrameWork/Reference Finder", priority = 230)]
        public static void Open()
        {
            var window = GetWindow<ReferenceFinderWindow>("Reference Finder");
            window.minSize = new Vector2(560, 360);
            if (ValidTarget(Selection.activeObject))
            {
                if (!EditorUtility.IsPersistent(Selection.activeObject)) window.currentSceneOnly = true;
                window.SetTarget(Selection.activeObject);
            }
        }

        public static void OpenFor(UnityEngine.Object value, bool sceneOnly = true)
        {
            var window = GetWindow<ReferenceFinderWindow>("Reference Finder");
            window.currentSceneOnly = sceneOnly || !EditorUtility.IsPersistent(value);
            window.SetTarget(value); window.Show();
            if (ValidTarget(value)) window.BeginScan();
        }

        [MenuItem("GameObject/FrameWork/Find References", false, 49)]
        private static void OpenFromHierarchy(MenuCommand command)
        {
            var window = GetWindow<ReferenceFinderWindow>("Reference Finder");
            window.currentSceneOnly = true;
            window.SetTarget(command.context != null ? command.context : Selection.activeObject);
        }

        [MenuItem("Assets/Find References", priority = 2000)]
        private static void OpenFromSelection() => Open();

        [MenuItem("Assets/Find References", true)]
        private static bool ValidateSelection() => ValidTarget(Selection.activeObject);

        private static bool ValidTarget(Object value)
        {
            string path = AssetDatabase.GetAssetPath(value);
            return value != null && ((!string.IsNullOrEmpty(path) && !AssetDatabase.IsValidFolder(path)) ||
                value is GameObject go && go.scene.IsValid() || value is Component component && component.gameObject.scene.IsValid());
        }

        private void OnEnable()
        {
            minSize = new Vector2(560, 360);
            EditorApplication.update += ScanBatch;
            EditorApplication.projectChanged += ProjectChanged;
            AssemblyReloadEvents.beforeAssemblyReload += StopScan;
        }

        private void OnDisable()
        {
            StopScan();
            EditorApplication.update -= ScanBatch;
            EditorApplication.projectChanged -= ProjectChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= StopScan;
        }

        private void ProjectChanged()
        {
            StopScan();
            results.Clear();
            filterDirty = true;
            status = "Project vừa thay đổi. Bấm Find References để quét lại dữ liệu mới.";
            Repaint();
        }

        private void SetTarget(Object value)
        {
            StopScan();
            target = value;
            results.Clear();
            filterDirty = true;
            status = "Bấm Find References để bắt đầu quét.";
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Reference Finder", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            currentSceneOnly = GUILayout.Toolbar(currentSceneOnly ? 0 : 1, new[] { "Current Scene", "Project Assets" }) == 0;
            if (EditorGUI.EndChangeCheck()) SetTarget(target);
            EditorGUILayout.HelpBox(currentSceneOnly ?
                "Chọn object trong Scene/Hierarchy hoặc kéo asset vào. Chỉ tìm trong scene đang active, gồm cả object bị tắt; không cần lưu scene." :
                "Tìm asset tham chiếu trực tiếp hoặc gián tiếp tới file đã chọn. Chỉ quét Assets; không sửa dữ liệu.", MessageType.Info);
            var chosen = EditorGUILayout.ObjectField("Target", target, typeof(Object), currentSceneOnly);
            if (chosen != target) SetTarget(chosen);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(scanning))
                {
                    EditorGUI.BeginChangeCheck();
                    includeIndirect = EditorGUILayout.ToggleLeft("Include Indirect", includeIndirect, GUILayout.Width(150));
                    if (!currentSceneOnly) includeOtherAssets = EditorGUILayout.ToggleLeft("Include Other Assets", includeOtherAssets);
                    if (EditorGUI.EndChangeCheck()) SetTarget(target);
                }
            }
            EditorGUILayout.LabelField(currentSceneOnly ? "Scene đang quét: " + SceneManager.GetActiveScene().name :
                "Mặc định tìm scene và prefab. Bật Include Other Assets để tìm cả material, ScriptableObject và các loại asset khác.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!ValidTarget(target) || !currentSceneOnly && !EditorUtility.IsPersistent(target) || scanning || EditorApplication.isCompiling || EditorApplication.isUpdating))
                    if (GUILayout.Button("Find References")) BeginScan();
                using (new EditorGUI.DisabledScope(!scanning))
                    if (GUILayout.Button("Cancel", GUILayout.Width(75)))
                    {
                        StopScan();
                        status = $"Đã hủy sau {cursor} mục. Kết quả bên dưới chưa đầy đủ.";
                    }
                using (new EditorGUI.DisabledScope(!ValidTarget(Selection.activeObject) || scanning))
                    if (GUILayout.Button("Use Selection", GUILayout.Width(110))) SetTarget(Selection.activeObject);
            }
            if (target != null && (!ValidTarget(target) || !currentSceneOnly && !EditorUtility.IsPersistent(target)))
                EditorGUILayout.HelpBox("Chọn object hoặc asset hợp lệ. Object trong scene chỉ dùng với Current Scene; không hỗ trợ thư mục.", MessageType.Warning);
            if (!currentSceneOnly && target != null && AssetDatabase.IsSubAsset(target))
                EditorGUILayout.HelpBox("Đang tìm theo cả file chứa sub-asset. Kết quả có thể tham chiếu tới sub-asset khác trong cùng file.", MessageType.Warning);
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            if (scanning)
            {
                var rect = GUILayoutUtility.GetRect(1, 18, GUILayout.ExpandWidth(true));
                int count = currentSceneOnly ? sceneCandidates.Length : candidates.Length;
                EditorGUI.ProgressBar(rect, count == 0 ? 1 : (float)cursor / count, $"{cursor}/{count}");
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                search = EditorGUILayout.TextField("Filter Results", search);
                if (EditorGUI.EndChangeCheck()) filterDirty = true;
                if (GUILayout.Button("Clear", GUILayout.Width(55))) { search = ""; filterDirty = true; }
                using (new EditorGUI.DisabledScope(results.Count == 0))
                    if (GUILayout.Button("Copy Paths", GUILayout.Width(90)))
                    {
                        UpdateFilter();
                        EditorGUIUtility.systemCopyBuffer = string.Join("\n", visibleResults.Select(item => item.Path));
                    }
            }
            DrawResults();
            EditorGUILayout.HelpBox(currentSceneOnly ?
                "Kết quả ghi rõ component và thuộc tính giữ tham chiếu. Select chọn object; Frame đưa Scene View tới object. Không tìm được biến không serialize hoặc tham chiếu chỉ tạo bằng code." :
                "Trực tiếp: file chứa dependency tới asset. Gián tiếp: sử dụng qua asset trung gian. Không phát hiện đường dẫn Resources.Load, Addressables hoặc tham chiếu chỉ được tạo bằng code. Kết quả dựa trên dữ liệu đã lưu/import.", MessageType.None);
        }

        private void BeginScan()
        {
            if (!ValidTarget(target)) return;
            scanTarget = AssetDatabase.GetAssetPath(target);
            sceneTarget = target;
            scannedScene = SceneManager.GetActiveScene();
            if (currentSceneOnly)
                sceneCandidates = SceneComponents(scannedScene);
            else candidates = CandidatePaths(includeOtherAssets);
            dependencyCache.Clear();
            results.Clear();
            cursor = failures = 0;
            scroll = Vector2.zero;
            filterDirty = true;
            scanning = true;
            status = "Đang quét dependency; bạn có thể tiếp tục dùng Editor hoặc bấm Cancel.";
        }

        internal static string[] CandidatePaths(bool otherAssets)
        {
            // Không quét package và thư mục; tránh coi file .meta là một asset riêng.
            IEnumerable<string> paths = otherAssets ? AssetDatabase.GetAllAssetPaths() :
                AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Concat(
                    AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })).Select(AssetDatabase.GUIDToAssetPath);
            return paths.Where(path => path.StartsWith("Assets/", StringComparison.Ordinal) &&
                !AssetDatabase.IsValidFolder(path) && !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                .Distinct().OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal static Result FindReference(string path, string targetPath, bool indirect)
        {
            if (path == targetPath) return null;
            if (Array.IndexOf(AssetDatabase.GetDependencies(path, false), targetPath) >= 0)
                return new Result { Path = path, Direct = true };
            if (indirect && Array.IndexOf(AssetDatabase.GetDependencies(path, true), targetPath) >= 0)
                return new Result { Path = path, Direct = false };
            return null;
        }

        private void ScanBatch()
        {
            if (currentSceneOnly && results.Count > 0 && scannedScene != SceneManager.GetActiveScene())
            {
                StopScan(); results.Clear(); filterDirty = true;
                status = "Scene đang active đã thay đổi. Hãy quét lại.";
                Repaint();
            }
            if (!scanning) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var timer = Stopwatch.StartNew();
            if (currentSceneOnly && (!scannedScene.IsValid() || scannedScene != SceneManager.GetActiveScene() || sceneTarget == null))
            {
                StopScan(); results.Clear(); filterDirty = true;
                status = "Scene hoặc đối tượng đã thay đổi. Hãy quét lại.";
                Repaint(); return;
            }
            int count = currentSceneOnly ? sceneCandidates.Length : candidates.Length;
            // Chia việc theo khung hình, tránh giữ Editor trong một vòng quét dài.
            while (cursor < count && timer.ElapsedMilliseconds < 8)
            {
                string path = currentSceneOnly ? "component trong scene" : candidates[cursor];
                try
                {
                    if (currentSceneOnly)
                    {
                        results.AddRange(FindSceneReferences(sceneCandidates[cursor], sceneTarget, includeIndirect, dependencyCache));
                        filterDirty = true;
                    }
                    else
                    {
                        var result = FindReference(path, scanTarget, includeIndirect);
                        if (result != null) { results.Add(result); filterDirty = true; }
                    }
                }
                catch (Exception exception)
                {
                    failures++;
                    UnityEngine.Debug.LogWarning($"Reference Finder không đọc được {path}: {exception.Message}");
                }
                cursor++;
            }
            if (cursor == count)
            {
                scanning = false;
                status = $"Đã quét {cursor} mục; tìm thấy {results.Count} tham chiếu." +
                    (failures == 0 ? "" : $" Không đọc được {failures} file; xem Console để biết chi tiết.");
                candidates = null;
                sceneCandidates = null;
                dependencyCache.Clear();
            }
            Repaint();
        }

        private void StopScan() { scanning = false; candidates = null; sceneCandidates = null; dependencyCache.Clear(); }

        internal static Component[] SceneComponents(Scene scene) => !scene.IsValid() ? Array.Empty<Component>() :
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Component>(true)).Where(item => item != null).ToArray();

        internal static List<Result> FindSceneReferences(Component owner, Object selected, bool indirect,
            Dictionary<string, string[]> cache = null)
        {
            var found = new List<Result>();
            if (owner == null || selected == null) return found;
            string selectedPath = AssetDatabase.GetAssetPath(selected);
            if (owner is Transform)
            {
                // Transform chỉ dùng để nhận diện prefab instance; bỏ liên kết cha/con tự động.
                if (!string.IsNullOrEmpty(selectedPath) && selected is GameObject)
                {
                    Object source = PrefabUtility.GetCorrespondingObjectFromSource(owner.gameObject);
                    bool direct = true;
                    while (source != null)
                    {
                        if (AssetDatabase.GetAssetPath(source) == selectedPath)
                        {
                            if (direct || indirect) found.Add(SceneResult(owner, "Prefab Source", direct));
                            break;
                        }
                        if (!indirect) break;
                        source = PrefabUtility.GetCorrespondingObjectFromSource(source);
                        direct = false;
                    }
                }
                return found;
            }
            var serialized = new SerializedObject(owner);
            try
            {
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference ||
                        property.propertyPath == "m_GameObject" || property.propertyPath == "m_CorrespondingSourceObject" ||
                        property.propertyPath == "m_PrefabInstance" || property.propertyPath == "m_PrefabAsset") continue;
                    var reference = property.objectReferenceValue;
                    if (reference == null) continue;
                    bool direct = reference == selected || selected is GameObject go &&
                        reference is Component component && component.gameObject == go;
                    if (direct) { found.Add(SceneResult(owner, property.propertyPath, true)); continue; }
                    if (!indirect || string.IsNullOrEmpty(selectedPath)) continue;
                    string referencePath = AssetDatabase.GetAssetPath(reference);
                    if (string.IsNullOrEmpty(referencePath) || referencePath == selectedPath) continue;
                    string[] dependencies;
                    if (cache == null || !cache.TryGetValue(referencePath, out dependencies))
                    {
                        dependencies = AssetDatabase.GetDependencies(referencePath, true);
                        if (cache != null) cache[referencePath] = dependencies;
                    }
                    if (Array.IndexOf(dependencies, selectedPath) >= 0) found.Add(SceneResult(owner, property.propertyPath, false));
                }
            }
            finally { serialized.Dispose(); }
            return found;
        }

        private static Result SceneResult(Component owner, string property, bool direct)
        {
            return new Result { Owner = owner, Property = property, Direct = direct,
                Path = ToolEditorUtility.HierarchyPath(owner.gameObject) + " · " + owner.GetType().Name + " · " + property };
        }

        private void UpdateFilter()
        {
            if (!filterDirty) return;
            filterDirty = false;
            visibleResults.Clear();
            foreach (var result in results)
                if (string.IsNullOrWhiteSpace(search) || result.Path.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    visibleResults.Add(result);
        }

        private void DrawResults()
        {
            UpdateFilter();
            EditorGUILayout.LabelField($"Hiển thị {visibleResults.Count}/{results.Count} kết quả", EditorStyles.miniLabel);
            // Chỉ vẽ các hàng đang hiển thị để danh sách lớn không làm chậm IMGUI.
            var viewport = GUILayoutUtility.GetRect(1, 10000, 80, 10000, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            float contentHeight = visibleResults.Count * RowHeight;
            scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, Mathf.Max(1, viewport.width - 18), contentHeight));
            int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / RowHeight));
            int last = Mathf.Min(visibleResults.Count, first + Mathf.CeilToInt(viewport.height / RowHeight) + 1);
            float width = Mathf.Max(1, viewport.width - 22);
            for (int i = first; i < last; i++)
            {
                var result = visibleResults[i];
                var row = new Rect(0, i * RowHeight, width, RowHeight - 3);
                GUI.Box(row, GUIContent.none, EditorStyles.helpBox);
                GUI.Label(new Rect(5, row.y + 3, Mathf.Max(1, width - 205), 18),
                    new GUIContent(result.Owner != null ? result.Owner.name + " · " + result.Owner.GetType().Name : Path.GetFileName(result.Path), result.Path), EditorStyles.boldLabel);
                GUI.Label(new Rect(5, row.y + 22, Mathf.Max(1, width - 10), 18),
                    new GUIContent(result.Path, result.Path), EditorStyles.miniLabel);
                GUI.Label(new Rect(width - 202, row.y + 3, 80, 18), result.Direct ? "Trực tiếp" : "Gián tiếp", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(result.Property != null && result.Owner == null))
                {
                if (GUI.Button(new Rect(width - 122, row.y + 3, 58, 18), result.Owner != null ? "Inspect" : "Select"))
                {
                    if (result.Owner != null) ToolEditorUtility.Inspect(result.Owner,
                        result.Property == "Prefab Source" ? "m_CorrespondingSourceObject" : result.Property);
                    else ToolEditorUtility.SelectComponent(AssetDatabase.LoadMainAssetAtPath(result.Path));
                }
                if (GUI.Button(new Rect(width - 60, row.y + 3, 55, 18), result.Owner != null ? "Frame" : "Open"))
                {
                    if (result.Owner != null)
                    {
                        ToolEditorUtility.Select(((Component)result.Owner).gameObject, true);
                    }
                    else AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(result.Path));
                }
                }
            }
            GUI.EndScrollView();
        }
    }
}
