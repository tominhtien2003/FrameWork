using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FrameWork.Editor
{
    /// <summary>Chỉ mở đúng tool và truyền selection; không tự đổi màu, sửa pivot hoặc dữ liệu asset.</summary>
    public sealed class QuickActionsWindow : EditorWindow
    {
        public enum ContextKind { None, SceneObject, Asset, Folder }
        [SerializeField] private bool otherTools;
        private Object target;
        private GameObject sceneObject;
        private ContextKind kind;
        private bool hasColliders;
        private bool hasModel;
        private bool dirty = true;
        private Vector2 scroll;

        [MenuItem("Tools/FrameWork/Quick Actions %#q", priority = 200)]
        public static void Open()
        {
            var window = GetWindow<QuickActionsWindow>("Quick Actions");
            window.dirty = true; window.Show(); window.Focus();
        }

        [MenuItem("GameObject/FrameWork/Quick Actions", false, 48)]
        private static void OpenFromHierarchy(MenuCommand command)
        {
            if (command.context is GameObject value && Array.IndexOf(Selection.gameObjects, value) < 0) Selection.activeGameObject = value;
            Open();
        }

        [MenuItem("Assets/FrameWork/Quick Actions", priority = 1990)]
        private static void OpenFromProject() => Open();

        private void OnEnable()
        {
            minSize = new Vector2(360, 400);
            Selection.selectionChanged += Invalidate;
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.projectChanged += Invalidate;
            Undo.undoRedoPerformed += Invalidate;
            ObjectChangeEvents.changesPublished += ComponentsChanged;
            dirty = true;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= Invalidate;
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.projectChanged -= Invalidate;
            Undo.undoRedoPerformed -= Invalidate;
            ObjectChangeEvents.changesPublished -= ComponentsChanged;
        }

        private void Invalidate() { dirty = true; Repaint(); }

        private void ComponentsChanged(ref ObjectChangeEventStream stream)
        {
            for (int index = 0; index < stream.length; index++)
                if (stream.GetEventType(index) == ObjectChangeKind.ChangeGameObjectStructure ||
                    stream.GetEventType(index) == ObjectChangeKind.ChangeGameObjectStructureHierarchy)
                {
                    Invalidate(); return;
                }
        }

        public static ContextKind Classify(Object value)
        {
            if (value == null) return ContextKind.None;
            if (EditorUtility.IsPersistent(value))
            {
                string path = AssetDatabase.GetAssetPath(value);
                return AssetDatabase.IsValidFolder(path) ? ContextKind.Folder : ContextKind.Asset;
            }
            var gameObject = value is GameObject go ? go : (value as Component)?.gameObject;
            return gameObject != null && gameObject.scene.IsValid() ? ContextKind.SceneObject : ContextKind.None;
        }

        private void UpdateContext()
        {
            if (!dirty && target == Selection.activeObject) return;
            dirty = false; target = Selection.activeObject; kind = Classify(target);
            sceneObject = kind == ContextKind.SceneObject ? target is GameObject go ? go : ((Component)target).gameObject : null;
            var selected = SceneSelection();
            hasColliders = selected.Any(value => value.GetComponentInChildren<Collider>(true) != null || value.GetComponentInChildren<Collider2D>(true) != null);
            hasModel = selected.Any(value => value.GetComponentInChildren<Renderer>(true) != null || value.GetComponentInChildren<MeshFilter>(true) != null);
        }

        private static GameObject[] SceneSelection() => Selection.objects.Select(value => value is GameObject go ? go : (value as Component)?.gameObject)
            .Where(value => value != null && !EditorUtility.IsPersistent(value) && value.scene.IsValid()).Distinct().ToArray();

        private static void NormalizeSceneSelection() => Selection.objects = SceneSelection().Cast<Object>().ToArray();

        private void OnGUI()
        {
            UpdateContext();
            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Chọn object trong Scene/Hierarchy hoặc asset trong Project. Ctrl+Shift+Q mở nhanh. Nút bên dưới mở tool đúng ngữ cảnh; không tự thay đổi dữ liệu.", MessageType.Info);
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Primary Selection", target, typeof(Object), true);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (kind == ContextKind.SceneObject) DrawSceneActions();
            else if (kind == ContextKind.Asset || kind == ContextKind.Folder) DrawAssetActions();
            else EditorGUILayout.HelpBox("Chưa có selection phù hợp. Chọn object hoặc asset để hiện thao tác.", MessageType.None);
            otherTools = EditorGUILayout.Foldout(otherTools, "Other Tools", true);
            if (otherTools)
            {
                if (GUILayout.Button("Game Debugger")) EditorApplication.ExecuteMenuItem("Tools/FrameWork/Game Debugger");
                if (GUILayout.Button("Allocation Callsite Report")) EditorApplication.ExecuteMenuItem("Tools/FrameWork/Allocation Callsite Report");
                if (GUILayout.Button("Missing Reference Scanner")) MissingReferenceScannerWindow.Open();
                if (GUILayout.Button("Refresh Context")) Invalidate();
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawSceneActions()
        {
            if (GUILayout.Button("Find References")) ReferenceFinderWindow.OpenFor(target);
            bool activeScene = sceneObject.scene == SceneManager.GetActiveScene();
            using (new EditorGUI.DisabledScope(!activeScene))
                if (GUILayout.Button("Scan Missing References")) MissingReferenceScannerWindow.OpenFor(sceneObject);
            if (!activeScene) EditorGUILayout.HelpBox("Scanner và Collider Viewer chỉ thao tác trong scene đang active. Đặt scene của object làm active nếu muốn dùng các nút này.", MessageType.None);
            if (hasColliders)
            using (new EditorGUI.DisabledScope(!activeScene))
            {
                if (GUILayout.Button("Collider Colors / See Through")) { NormalizeSceneSelection(); ColliderViewerWindow.OpenForSelection(); }
                if (GUILayout.Button("Collider Colors by Layer")) { NormalizeSceneSelection(); ColliderViewerWindow.OpenForLayer(sceneObject.layer); }
            }
            if (hasModel)
            using (new EditorGUI.DisabledScope(Application.isPlaying || sceneObject.transform is RectTransform))
                if (GUILayout.Button("Preview Pivot / Create Wrapper")) { NormalizeSceneSelection(); PivotWrapperWindow.Open(); }
            if (GUILayout.Button("Frame Selection"))
            {
                if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
                else ToolEditorUtility.Select(sceneObject, true);
            }
            EditorGUILayout.HelpBox("Find References và Scan dùng object chính. Collider và Pivot giữ toàn bộ selection đang chọn. Bạn vẫn chọn màu hoặc xác nhận tạo wrapper trong tool tương ứng.", MessageType.None);
        }

        private void DrawAssetActions()
        {
            if (kind == ContextKind.Asset)
            {
                if (GUILayout.Button("Find References in Current Scene")) ReferenceFinderWindow.OpenFor(target);
                if (GUILayout.Button("Find References in Project")) ReferenceFinderWindow.OpenFor(target, false);
            }
            string path = AssetDatabase.GetAssetPath(target);
            bool inAssets = path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal);
            using (new EditorGUI.DisabledScope(!inAssets))
                if (GUILayout.Button(kind == ContextKind.Folder ? "Scan Folder Sizes" : "View Asset Size")) AssetSizeViewerWindow.OpenFor(target);
            if (!inAssets) EditorGUILayout.HelpBox("Asset Size Viewer chỉ thống kê Assets; asset trong package vẫn dùng được với Reference Finder.", MessageType.None);
            if (kind == ContextKind.Asset && GUILayout.Button("Open Asset")) AssetDatabase.OpenAsset(target);
        }
    }
}
