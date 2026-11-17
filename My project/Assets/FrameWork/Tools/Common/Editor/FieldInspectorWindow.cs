using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Editor
{
    /// <summary>Inspector tập trung vào đúng instance component và property path, không phụ thuộc Inspector đang khóa.</summary>
    public sealed class FieldInspectorWindow : EditorWindow
    {
        [SerializeField] private Object owner;
        [SerializeField] private string propertyPath;
        [SerializeField] private bool showFullComponent;
        private SerializedObject serialized;
        private UnityEditor.Editor fullEditor;
        private Vector2 scroll;

        public Object InspectedObject => owner;
        public string PropertyPath => propertyPath;

        public static FieldInspectorWindow ShowFor(Object target, string path)
        {
            var window = GetWindow<FieldInspectorWindow>("Field Inspector");
            window.Release();
            window.owner = target; window.propertyPath = path ?? "";
            window.scroll = Vector2.zero;
            ToolEditorUtility.SelectComponent(target);
            window.Show(); window.Focus(); window.Repaint();
            return window;
        }

        private void OnEnable() { minSize = new Vector2(430, 320); Undo.undoRedoPerformed += Repaint; }
        private void OnDisable() { Undo.undoRedoPerformed -= Repaint; Release(); }

        private void Release()
        {
            serialized?.Dispose(); serialized = null;
            if (fullEditor != null) DestroyImmediate(fullEditor);
            fullEditor = null;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Field Inspector", EditorStyles.boldLabel);
            if (owner == null)
            {
                EditorGUILayout.HelpBox("Đối tượng không còn tồn tại. Hãy quét lại rồi chọn kết quả mới.", MessageType.Info);
                return;
            }
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Target", owner, typeof(Object), true);
            EditorGUILayout.SelectableLabel(propertyPath, EditorStyles.wordWrappedLabel, GUILayout.Height(34));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Select Component")) ToolEditorUtility.SelectComponent(owner);
                if (GUILayout.Button("Frame") && owner is Component component) ToolEditorUtility.Select(component.gameObject, true);
                if (GUILayout.Button("Copy Field Path")) EditorGUIUtility.systemCopyBuffer = propertyPath;
            }
            if (serialized == null) serialized = new SerializedObject(owner);
            serialized.Update();
            var property = string.IsNullOrEmpty(propertyPath) ? null : serialized.FindProperty(propertyPath);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (property != null)
            {
                EditorGUILayout.HelpBox("Field bên dưới thuộc đúng component trong kết quả. Sửa giá trị hỗ trợ Undo; không tự tìm field khác cùng tên.", MessageType.None);
                property.isExpanded = true;
                var rect = EditorGUILayout.GetControlRect(false, EditorGUI.GetPropertyHeight(property, true) + 10);
                EditorGUI.DrawRect(rect, new Color(1, 0.7f, 0.1f, 0.22f));
                rect.x += 5; rect.y += 5; rect.width -= 10; rect.height -= 10;
                // Metadata cấu trúc prefab và component mất script chỉ được xem, không sửa trực tiếp.
                bool readOnly = owner is GameObject || propertyPath == "m_CorrespondingSourceObject" || propertyPath == "m_PrefabInstance" || propertyPath == "m_PrefabAsset";
                using (new EditorGUI.DisabledScope(readOnly)) EditorGUI.PropertyField(rect, property, true);
                serialized.ApplyModifiedProperties();
            }
            else
                EditorGUILayout.HelpBox("Field không còn tồn tại hoặc đây là component bị mất script. Đã chọn đúng object; hãy kiểm tra Inspector và quét lại sau khi sửa.", MessageType.Warning);
            showFullComponent = EditorGUILayout.Foldout(showFullComponent, "Full Component", true);
            if (showFullComponent)
            {
                if (fullEditor == null) fullEditor = UnityEditor.Editor.CreateEditor(owner);
                if (fullEditor != null) fullEditor.OnInspectorGUI();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
