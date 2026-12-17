using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FrameWork.Editor
{
    /// <summary>Đặt điểm xoay mới bằng parent trung gian; không sửa mesh hoặc pivot của asset gốc.</summary>
    public sealed class PivotWrapperWindow : EditorWindow
    {
        internal enum PivotMode { Center, Bottom, Top, Left, Right, Front, Back, CustomOffset }
        [SerializeField] private PivotMode mode;
        [SerializeField] private Vector3 customOffset;
        [SerializeField] private bool preview = true;
        [SerializeField] private bool includeInactive = true;
        [SerializeField] private bool showBounds = true;
        [SerializeField] private Color previewColor = new Color(1, 0.3f, 0.8f, 1);
        [SerializeField] private string suffix = "_Pivot";
        private GameObject[] targets = Array.Empty<GameObject>();
        private Vector2 scroll;
        private string status = "Chọn object trong Scene/Hierarchy để xem trước điểm xoay.";

        [MenuItem("Tools/FrameWork/Pivot Preview & Wrapper", priority = 251)]
        public static void Open() => GetWindow<PivotWrapperWindow>("Pivot Wrapper");

        private void OnEnable()
        {
            minSize = new Vector2(460, 440);
            Selection.selectionChanged += UpdateSelection;
            EditorApplication.hierarchyChanged += UpdateSelection;
            Undo.undoRedoPerformed += UpdateSelection;
            SceneView.duringSceneGui += DrawPreview;
            UpdateSelection();
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= UpdateSelection;
            EditorApplication.hierarchyChanged -= UpdateSelection;
            Undo.undoRedoPerformed -= UpdateSelection;
            SceneView.duringSceneGui -= DrawPreview;
            SceneView.RepaintAll();
        }

        internal static GameObject[] SelectedRoots(IEnumerable<GameObject> selection)
        {
            var all = selection.Where(item => item != null && !EditorUtility.IsPersistent(item) && item.scene.IsValid()).Distinct().ToArray();
            return all.Where(item => !all.Any(other => other != item && item.transform.IsChildOf(other.transform))).ToArray();
        }

        private void UpdateSelection()
        {
            targets = SelectedRoots(Selection.gameObjects);
            Repaint(); SceneView.RepaintAll();
        }

        internal static string InvalidReason(GameObject target)
        {
            if (target == null || EditorUtility.IsPersistent(target) || !target.scene.IsValid()) return "Cần chọn object trong scene.";
            if (target.transform is RectTransform) return "Không hỗ trợ RectTransform để tránh làm sai anchor/layout UI.";
            if ((target.hideFlags & HideFlags.NotEditable) != 0) return "Object này không cho phép chỉnh sửa.";
            if (PrefabUtility.IsPartOfPrefabInstance(target) && !PrefabUtility.IsOutermostPrefabInstanceRoot(target))
                return "Không đổi parent của object bên trong prefab instance. Hãy chọn root prefab hoặc mở Prefab Mode.";
            var stage = PrefabStageUtility.GetPrefabStage(target);
            if (stage != null && stage.prefabContentsRoot == target) return "Không tạo parent mới cho root của Prefab Mode. Hãy chọn model con.";
            return null;
        }

        internal static Bounds BoundsFor(GameObject target, bool inactive)
        {
            Bounds bounds = new Bounds(target.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var renderer in target.GetComponentsInChildren<Renderer>(inactive))
            {
                if (!inactive && !renderer.gameObject.activeInHierarchy) continue;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!hasBounds)
                foreach (var collider in target.GetComponentsInChildren<Collider>(inactive))
                {
                    if (!collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                    if (!hasBounds) { bounds = collider.bounds; hasBounds = true; }
                    else bounds.Encapsulate(collider.bounds);
                }
            return bounds;
        }

        internal static Vector3 PivotFor(GameObject target, PivotMode mode, Vector3 offset, bool inactive)
        {
            if (mode == PivotMode.CustomOffset) return target.transform.TransformPoint(offset);
            var bounds = BoundsFor(target, inactive);
            var point = bounds.center;
            switch (mode)
            {
                case PivotMode.Bottom: point.y = bounds.min.y; break;
                case PivotMode.Top: point.y = bounds.max.y; break;
                case PivotMode.Left: point.x = bounds.min.x; break;
                case PivotMode.Right: point.x = bounds.max.x; break;
                case PivotMode.Front: point.z = bounds.max.z; break;
                case PivotMode.Back: point.z = bounds.min.z; break;
            }
            return point;
        }

        internal static GameObject Wrap(GameObject target, Vector3 pivot, string suffix)
        {
            string reason = InvalidReason(target);
            if (reason != null) throw new InvalidOperationException(reason);
            if (!Finite(pivot)) throw new ArgumentException("Vị trí pivot phải là số hữu hạn.");
            var transform = target.transform;
            var parent = transform.parent;
            if (parent != null && (Mathf.Abs(parent.lossyScale.x) < 0.000001f || Mathf.Abs(parent.lossyScale.y) < 0.000001f ||
                Mathf.Abs(parent.lossyScale.z) < 0.000001f || parent.localToWorldMatrix.determinant == 0))
                throw new InvalidOperationException("Parent có scale bằng hoặc quá gần 0; không thể tạo pivot an toàn.");
            Vector3 position = transform.localPosition;
            Quaternion rotation = transform.localRotation;
            Vector3 scale = transform.localScale;
            int sibling = transform.GetSiblingIndex();
            var wrapper = new GameObject(target.name + (string.IsNullOrWhiteSpace(suffix) ? "_Pivot" : suffix)) { layer = target.layer };
            SceneManager.MoveGameObjectToScene(wrapper, target.scene);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = parent != null ? parent.InverseTransformPoint(pivot) : pivot;
            wrapper.transform.localRotation = Quaternion.identity;
            wrapper.transform.localScale = Vector3.one;
            wrapper.transform.SetSiblingIndex(sibling);
            Undo.RegisterCreatedObjectUndo(wrapper, "Tạo pivot wrapper");
            Undo.SetTransformParent(transform, wrapper.transform, "Đặt model vào pivot wrapper");
            Undo.RecordObject(transform, "Giữ nguyên transform của model");
            // Wrapper chỉ thêm tịnh tiến trong hệ parent, nên giữ được cả ma trận có shear.
            transform.localPosition = position - wrapper.transform.localPosition;
            transform.localRotation = rotation;
            transform.localScale = scale;
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
            EditorSceneManager.MarkSceneDirty(target.scene);
            return wrapper;
        }

        internal static bool Finite(Vector3 value) => !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Pivot Preview & Wrapper", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Chọn model trong scene, xem trước điểm xoay rồi Create Wrappers. Tool thêm object cha rỗng; không sửa mesh gốc. Ctrl+Z để hoàn tác.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            mode = (PivotMode)EditorGUILayout.EnumPopup("Pivot Position", mode);
            if (mode == PivotMode.CustomOffset) customOffset = EditorGUILayout.Vector3Field("Local Offset", customOffset);
            preview = EditorGUILayout.Toggle("Enable Preview", preview);
            showBounds = EditorGUILayout.Toggle("Show Bounds", showBounds);
            includeInactive = EditorGUILayout.Toggle("Include Inactive", includeInactive);
            previewColor = EditorGUILayout.ColorField("Preview Color", previewColor);
            suffix = EditorGUILayout.TextField("Name Suffix", suffix);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
            EditorGUILayout.LabelField($"Đã chọn {targets.Length} root object; bỏ qua object con nếu parent cũng được chọn.", EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying || targets.Length == 0 || mode == PivotMode.CustomOffset && !Finite(customOffset)))
                if (GUILayout.Button("Create Wrappers", GUILayout.Height(28))) CreateWrappers();
            if (GUILayout.Button("Refresh Selection")) UpdateSelection();
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var target in targets)
            {
                if (target == null) continue;
                string reason = InvalidReason(target);
                EditorGUILayout.ObjectField(target, typeof(GameObject), true);
                if (reason != null) EditorGUILayout.HelpBox(reason, MessageType.Warning);
                else EditorGUILayout.LabelField("Pivot World: " + PivotFor(target, mode, customOffset, includeInactive).ToString("F3"), EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.HelpBox("Center/Bottom/... dựa trên bounds theo trục World. Custom Offset dùng hệ Local của model; chọn một object để kéo handle trong Scene View. Wrapper giữ hướng trục của parent cũ, local scale = 1. Collider inactive không có bounds khả dụng, kể cả khi bật Include Inactive. Object không có renderer/collider hợp lệ dùng vị trí hiện tại.", MessageType.None);
        }

        private void CreateWrappers()
        {
            var created = new List<GameObject>();
            var skipped = new List<string>();
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Tạo pivot wrapper");
            foreach (var target in targets)
            {
                try { created.Add(Wrap(target, PivotFor(target, mode, customOffset, includeInactive), suffix)); }
                catch (Exception exception) { skipped.Add(target != null ? target.name + ": " + exception.Message : "Object đã bị hủy."); }
            }
            Undo.CollapseUndoOperations(group);
            if (created.Count > 0) Selection.objects = created.Cast<Object>().ToArray();
            status = $"Đã tạo {created.Count} wrapper." + (skipped.Count == 0 ? "" : " Bỏ qua: " + string.Join("; ", skipped));
        }

        private void DrawPreview(SceneView view)
        {
            if (!preview || Application.isPlaying || Event.current == null) return;
            var depth = Handles.zTest;
            try
            {
                Handles.zTest = CompareFunction.Always;
                using (new Handles.DrawingScope(previewColor, Matrix4x4.identity))
                    foreach (var target in targets)
                    {
                        if (target == null || InvalidReason(target) != null) continue;
                        var pivot = PivotFor(target, mode, customOffset, includeInactive);
                        if (!Finite(pivot)) continue;
                        if (showBounds)
                        {
                            var bounds = BoundsFor(target, includeInactive);
                            Handles.DrawWireCube(bounds.center, bounds.size);
                        }
                        float size = HandleUtility.GetHandleSize(pivot) * 0.12f;
                        Handles.DrawLine(pivot - Vector3.right * size, pivot + Vector3.right * size);
                        Handles.DrawLine(pivot - Vector3.up * size, pivot + Vector3.up * size);
                        Handles.DrawLine(pivot - Vector3.forward * size, pivot + Vector3.forward * size);
                        Handles.Label(pivot + Vector3.up * size, target.name + " · Pivot");
                        if (mode == PivotMode.CustomOffset && targets.Length == 1)
                        {
                            EditorGUI.BeginChangeCheck();
                            var moved = Handles.PositionHandle(pivot, Quaternion.identity);
                            if (EditorGUI.EndChangeCheck())
                            {
                                Undo.RecordObject(this, "Di chuyển điểm xem trước pivot");
                                customOffset = target.transform.InverseTransformPoint(moved);
                                Repaint();
                            }
                        }
                    }
            }
            finally { Handles.zTest = depth; }
        }
    }
}
