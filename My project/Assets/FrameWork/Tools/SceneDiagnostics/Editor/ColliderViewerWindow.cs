using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FrameWork.Editor
{
    /// <summary>Vẽ collider trong Scene View; không thêm, sửa hoặc xóa collider của game.</summary>
    public sealed class ColliderViewerWindow : EditorWindow
    {
        [SerializeField] private bool show;
        [SerializeField] private bool show3D = true;
        [SerializeField] private bool show2D = true;
        [SerializeField] private bool includeInactive;
        [SerializeField] private bool includeDisabled;
        [SerializeField] private bool selectedOnly;
        [SerializeField] private bool seeThrough = true;
        [SerializeField] private int layerMask = -1;
        [SerializeField] private int triggerFilter;
        [SerializeField] private Color solidColor = new Color(0.1f, 0.9f, 1f, 0.9f);
        [SerializeField] private Color triggerColor = new Color(1f, 0.6f, 0.1f, 0.9f);
        [SerializeField] private Color disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.65f);
        [SerializeField] private Color paintColor = new Color(0.2f, 1f, 0.3f, 1f);
        [SerializeField] private int paintLayers = -1;
        [SerializeField] private bool paintChildren = true;
        [SerializeField] private bool selectionSeeThrough = true;
        [SerializeField] private bool layerSeeThrough = true;
        [SerializeField] private bool advanced;
        private string paintStatus = "";
        private readonly List<Component> colliders = new List<Component>();
        private readonly List<Component> visible = new List<Component>();
        private readonly List<Vector3> lines = new List<Vector3>();
        private readonly Dictionary<Mesh, Vector3[]> meshCache = new Dictionary<Mesh, Vector3[]>();
        private Scene scene;
        private double nextRefresh;
        private Vector2 scroll;
        private int approximate;
        private bool limited;
        private string[] layerNames;
        private bool hierarchyDirty = true;
        private bool filterDirty = true;
        private bool selectionDirty = true;
        private Component[] selectionTargets = Array.Empty<Component>();

        private void RefreshLayerNames()
        {
            // API của Unity chỉ được gọi sau khi cửa sổ đã khởi tạo, không gọi từ field initializer.
            layerNames = Enumerable.Range(0, 32).Select(index =>
            {
                string name = LayerMask.LayerToName(index);
                return string.IsNullOrEmpty(name) ? "Layer " + index : name;
            }).ToArray();
        }

        [MenuItem("Tools/FrameWork/Collider Viewer", priority = 241)]
        public static void Open() => GetWindow<ColliderViewerWindow>("Collider Viewer");

        public static void OpenForSelection()
        {
            var window = GetWindow<ColliderViewerWindow>("Collider Viewer");
            window.show = true; window.selectedOnly = true;
            window.includeInactive = window.includeDisabled = true;
            window.selectionDirty = true; window.Refresh(); window.Show(); SceneView.RepaintAll();
        }

        public static void OpenForLayer(int layer)
        {
            var window = GetWindow<ColliderViewerWindow>("Collider Viewer");
            window.show = true; window.selectedOnly = false;
            window.paintLayers = window.layerMask = 1 << layer;
            window.includeInactive = window.includeDisabled = true;
            window.selectionDirty = true; window.Refresh(); window.Show(); SceneView.RepaintAll();
        }

        private void OnEnable()
        {
            RefreshLayerNames();
            minSize = new Vector2(490, 580);
            SceneView.duringSceneGui += DrawScene;
            EditorApplication.update += UpdateViewer;
            EditorApplication.hierarchyChanged += MarkDirty;
            ObjectChangeEvents.changesPublished += ObjectsChanged;
            Undo.undoRedoPerformed += InvalidateMeshCache;
            EditorApplication.projectChanged += InvalidateMeshCache;
            Selection.selectionChanged += SelectionChanged;
            Refresh();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            EditorApplication.update -= UpdateViewer;
            EditorApplication.hierarchyChanged -= MarkDirty;
            ObjectChangeEvents.changesPublished -= ObjectsChanged;
            Undo.undoRedoPerformed -= InvalidateMeshCache;
            EditorApplication.projectChanged -= InvalidateMeshCache;
            Selection.selectionChanged -= SelectionChanged;
            meshCache.Clear();
            SceneView.RepaintAll();
        }

        private void MarkDirty() { hierarchyDirty = selectionDirty = filterDirty = true; Repaint(); if (show) SceneView.RepaintAll(); }
        private void InvalidateMeshCache() { meshCache.Clear(); MarkDirty(); }
        private void SelectionChanged() { selectionDirty = filterDirty = true; Repaint(); if (show) SceneView.RepaintAll(); }

        private void ObjectsChanged(ref ObjectChangeEventStream stream)
        {
            filterDirty = selectionDirty = true;
            for (int index = 0; index < stream.length; index++)
            {
                var kind = stream.GetEventType(index);
                if (kind == ObjectChangeKind.ChangeGameObjectStructure || kind == ObjectChangeKind.ChangeGameObjectStructureHierarchy ||
                    kind == ObjectChangeKind.CreateGameObjectHierarchy || kind == ObjectChangeKind.DestroyGameObjectHierarchy || kind == ObjectChangeKind.ChangeGameObjectParent)
                    hierarchyDirty = true;
            }
        }

        private void Refresh()
        {
            RefreshLayerNames();
            scene = SceneManager.GetActiveScene();
            colliders.Clear();
            foreach (var gameObject in ToolEditorUtility.SceneObjects(scene, true))
            {
                colliders.AddRange(gameObject.GetComponents<Collider>());
                colliders.AddRange(gameObject.GetComponents<Collider2D>());
            }
            nextRefresh = EditorApplication.timeSinceStartup + 0.5;
            hierarchyDirty = false; selectionDirty = true;
            Filter();
        }

        private void Filter()
        {
            filterDirty = false;
            visible.Clear();
            var selection = Selection.transforms;
            foreach (var collider in colliders)
                if (Matches(collider, show3D, show2D, includeInactive, includeDisabled, layerMask, triggerFilter) &&
                    (!selectedOnly || selection.Any(root => collider.transform == root || collider.transform.IsChildOf(root))))
                    visible.Add(collider);
        }

        internal static bool Matches(Component component, bool threeD, bool twoD, bool inactive, bool disabled, int layers, int triggers)
        {
            if (component == null || (layers & (1 << component.gameObject.layer)) == 0 ||
                !inactive && !component.gameObject.activeInHierarchy) return false;
            bool enabled;
            bool trigger;
            if (component is Collider collider) { if (!threeD) return false; enabled = collider.enabled; trigger = collider.isTrigger; }
            else if (component is Collider2D collider2D) { if (!twoD) return false; enabled = collider2D.enabled; trigger = collider2D.isTrigger; }
            else return false;
            return (disabled || enabled) && (triggers == 0 || triggers == 1 && !trigger || triggers == 2 && trigger);
        }

        private void UpdateViewer()
        {
            if (scene != SceneManager.GetActiveScene())
            {
                colliders.Clear(); visible.Clear(); meshCache.Clear();
                scene = SceneManager.GetActiveScene(); hierarchyDirty = selectionDirty = filterDirty = true;
                Repaint();
            }
            if (!show || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (hierarchyDirty || scene != SceneManager.GetActiveScene() || Application.isPlaying && EditorApplication.timeSinceStartup >= nextRefresh)
            {
                Refresh(); Repaint();
                if (show) SceneView.RepaintAll();
            }
            else if (filterDirty) { Filter(); Repaint(); SceneView.RepaintAll(); }
            else if (Application.isPlaying) SceneView.RepaintAll();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Collider Viewer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Hiển thị wireframe trong Scene View của scene đang active. Không tạo hoặc thay đổi collider.", MessageType.Info);
            EditorGUILayout.LabelField("Active Scene", SceneManager.GetActiveScene().name);
            DrawColorTools();
            EditorGUI.BeginChangeCheck();
            show = EditorGUILayout.Toggle("Enable Viewer", show);
            using (new EditorGUILayout.HorizontalScope())
            {
                show3D = EditorGUILayout.ToggleLeft("3D", show3D, GUILayout.Width(70));
                show2D = EditorGUILayout.ToggleLeft("2D", show2D, GUILayout.Width(70));
            }
            advanced = EditorGUILayout.Foldout(advanced, "Advanced", true);
            if (advanced)
            {
                seeThrough = EditorGUILayout.Toggle("Default See Through", seeThrough);
                layerMask = EditorGUILayout.MaskField("Layers", layerMask, layerNames);
                triggerFilter = EditorGUILayout.Popup("Collider Type", triggerFilter, new[] { "All", "Solid Only", "Trigger Only" });
                selectedOnly = EditorGUILayout.Toggle("Selected Only", selectedOnly);
                includeInactive = EditorGUILayout.Toggle("Include Inactive", includeInactive);
                includeDisabled = EditorGUILayout.Toggle("Include Disabled", includeDisabled);
                solidColor = EditorGUILayout.ColorField("Solid Color", solidColor);
                triggerColor = EditorGUILayout.ColorField("Trigger Color", triggerColor);
                disabledColor = EditorGUILayout.ColorField("Disabled Color", disabledColor);
                }
            if (EditorGUI.EndChangeCheck()) { selectionDirty = true; filterDirty = true; if (show) UpdateViewer(); SceneView.RepaintAll(); }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Refresh")) { meshCache.Clear(); Refresh(); SceneView.RepaintAll(); }
                if (GUILayout.Button("Reset Filters"))
                {
                    show3D = show2D = true; layerMask = -1; triggerFilter = 0;
                    selectedOnly = includeInactive = includeDisabled = false;
                    selectionDirty = true;
                    Filter(); SceneView.RepaintAll();
                }
                using (new EditorGUI.DisabledScope(visible.Count == 0))
                    if (GUILayout.Button("Select All")) Selection.objects = visible.Where(item => item != null).Select(item => item.gameObject).Distinct().ToArray();
            }
            EditorGUILayout.LabelField($"{visible.Count}/{colliders.Count} collider phù hợp bộ lọc", EditorStyles.miniLabel);
            if (show && (approximate > 0 || limited))
                EditorGUILayout.HelpBox($"Lượt vẽ gần nhất có {approximate} collider dùng khung thay thế/đơn giản hóa." +
                    (limited ? " Đã đạt giới hạn vẽ; dùng layer hoặc Selected Only để thu hẹp." : ""), MessageType.Warning);
            DrawList();
            EditorGUILayout.HelpBox("Màu riêng đã gán được ưu tiên hơn Solid/Trigger/Disabled Color. Collider chưa gán dùng màu mặc định. Convex Mesh, Terrain và loại chưa hỗ trợ chỉ vẽ bounds; mesh quá lớn/không đọc được cũng dùng bounds.", MessageType.None);
        }

        private void DrawColorTools()
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Assign Collider Colors", EditorStyles.boldLabel);
            paintColor = EditorGUILayout.ColorField("Paint Color", paintColor);
            EditorGUILayout.LabelField("Selection", EditorStyles.miniBoldLabel);
            EditorGUI.BeginChangeCheck();
            paintChildren = EditorGUILayout.Toggle("Include Children", paintChildren);
            if (EditorGUI.EndChangeCheck()) selectionDirty = true;
            selectionSeeThrough = EditorGUILayout.Toggle("See Through", selectionSeeThrough);
            if (scene != SceneManager.GetActiveScene()) selectionDirty = true;
            if (selectionDirty)
            {
                selectionTargets = ColliderColorStore.Targets(SceneManager.GetActiveScene(), Selection.objects, false, -1, paintChildren, show3D, show2D);
                selectionDirty = false;
            }
            var selected = selectionTargets;
            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(selected.Length == 0 || Application.isPlaying))
            {
                if (GUILayout.Button($"Apply to Selection ({selected.Length})")) Paint(selected, false, selectionSeeThrough);
                if (GUILayout.Button("Reset Selection")) Paint(selected, true, selectionSeeThrough);
            }
            EditorGUILayout.LabelField("Layer", EditorStyles.miniBoldLabel);
            paintLayers = EditorGUILayout.MaskField("Paint Layers", paintLayers, layerNames);
            layerSeeThrough = EditorGUILayout.Toggle("See Through", layerSeeThrough);
            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(paintLayers == 0 || Application.isPlaying || !show3D && !show2D))
            {
                if (GUILayout.Button("Apply to Layer")) Paint(ColliderColorStore.Targets(SceneManager.GetActiveScene(), Array.Empty<UnityEngine.Object>(), true, paintLayers, false, show3D, show2D), false, layerSeeThrough);
                if (GUILayout.Button("Reset Layer")) Paint(ColliderColorStore.Targets(SceneManager.GetActiveScene(), Array.Empty<UnityEngine.Object>(), true, paintLayers, false, show3D, show2D), true, layerSeeThrough);
            }
            EditorGUILayout.HelpBox("Selection và Layer có See Through riêng. Chọn màu và bật/tắt nhìn xuyên, rồi bấm Apply tương ứng. Reset xóa màu và chế độ riêng. Hỗ trợ Ctrl+Z; lưu scene để giữ thiết lập qua lần mở Unity sau.", MessageType.None);
            if (!string.IsNullOrEmpty(paintStatus)) EditorGUILayout.LabelField(paintStatus, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);
        }

        private void Paint(Component[] targets, bool reset, bool through)
        {
            ColliderColorStore.instance.Apply(targets, paintColor, reset, through);
            paintStatus = reset ? $"Đã xóa hiển thị riêng của {targets.Length} collider." :
                $"Đã gán màu và {(through ? "bật" : "tắt")} nhìn xuyên cho {targets.Length} collider.";
            show = true;
            // Hiển thị ngay các collider vừa đổi màu, kể cả khi bộ lọc trước đó đang ẩn chúng.
            layerMask = -1; triggerFilter = 0; selectedOnly = false;
            includeInactive = includeDisabled = true;
            Refresh(); SceneView.RepaintAll(); Repaint();
        }

        private void DrawList()
        {
            const float rowHeight = 24;
            var viewport = GUILayoutUtility.GetRect(1, 10000, 60, 10000, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            float width = Mathf.Max(1, viewport.width - 22);
            scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, width, visible.Count * rowHeight));
            int first = Mathf.Max(0, (int)(scroll.y / rowHeight));
            int last = Mathf.Min(visible.Count, first + Mathf.CeilToInt(viewport.height / rowHeight) + 1);
            for (int index = first; index < last; index++)
            {
                var component = visible[index];
                if (component == null) continue;
                float y = index * rowHeight;
                GUI.Label(new Rect(2, y, width - 130, 20), new GUIContent(component.name + " · " + component.GetType().Name, ToolEditorUtility.HierarchyPath(component.gameObject)));
                if (GUI.Button(new Rect(width - 125, y, 60, 20), "Select")) ToolEditorUtility.Select(component.gameObject, false);
                if (GUI.Button(new Rect(width - 60, y, 55, 20), "Frame")) ToolEditorUtility.Select(component.gameObject, true);
            }
            GUI.EndScrollView();
        }

        private void DrawScene(SceneView view)
        {
            if (!show || Event.current.type != EventType.Repaint || scene != SceneManager.GetActiveScene()) return;
            var previousColor = Handles.color;
            var previousDepth = Handles.zTest;
            var previousMatrix = Handles.matrix;
            try
            {
                Handles.matrix = Matrix4x4.identity;
                Handles.zTest = seeThrough ? CompareFunction.Always : CompareFunction.LessEqual;
                approximate = 0; limited = false;
                int segments = 0;
                foreach (var component in visible)
                {
                    if (component == null) continue;
                    if (segments >= 30000) { limited = true; break; }
                    bool enabled = component is Collider collider ? collider.enabled : ((Collider2D)component).enabled;
                    bool trigger = component is Collider collider3D ? collider3D.isTrigger : ((Collider2D)component).isTrigger;
                    Handles.color = !enabled || !component.gameObject.activeInHierarchy ? disabledColor : trigger ? triggerColor : solidColor;
                    if (ColliderColorStore.instance.TryGet(component, out var customColor)) Handles.color = customColor;
                    Handles.zTest = ColliderColorStore.instance.SeeThroughFor(component, seeThrough) ? CompareFunction.Always : CompareFunction.LessEqual;
                    if (!ColliderWireGeometry.Build(component, lines, meshCache)) approximate++;
                    if (segments + lines.Count / 2 > 30000) limited = true;
                    for (int index = 0; index + 1 < lines.Count && segments < 30000; index += 2)
                    {
                        Handles.DrawLine(lines[index], lines[index + 1]); segments++;
                    }
                }
            }
            finally { Handles.color = previousColor; Handles.zTest = previousDepth; Handles.matrix = previousMatrix; }
        }
    }
}
