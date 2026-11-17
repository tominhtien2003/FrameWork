using System;
using FrameWork.Badges;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork.Editor.Badges
{
    [CustomEditor(typeof(BadgeView))]
    [CanEditMultipleObjects]
    internal sealed class BadgeViewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("key"), new GUIContent("Key", "Chọn key cha để tổng hợp các key con."));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("visualRoot"), new GUIContent("Visual Root", "Object con được bật/tắt; không gán object chứa BadgeView."));
            SerializedProperty mode = serializedObject.FindProperty("displayMode");
            EditorGUILayout.PropertyField(mode, new GUIContent("Display Mode", "Dot: chấm đỏ. Number: chỉ số lượng. DotAndNumber: cả hai."));
            if (mode.hasMultipleDifferentValues || mode.enumValueIndex != (int)BadgeDisplayMode.Dot)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("countLabel"), new GUIContent("Count Label", "Nhãn TextMeshPro nằm trong phần hiển thị badge."));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("maxCount"), new GUIContent("Max Count", "Ví dụ 99: số lớn hơn hiển thị 99+."));
            }
            serializedObject.ApplyModifiedProperties();

            if (targets.Length != 1) return;
            var view = (BadgeView)target;
            var visual = serializedObject.FindProperty("visualRoot").objectReferenceValue as GameObject;
            if (visual == null)
                EditorGUILayout.HelpBox("Assign a child object as Badge Visual, or use Create Dot Visual below.", MessageType.Info);
            else if (visual == view.gameObject || view.transform.IsChildOf(visual.transform))
                EditorGUILayout.HelpBox("Badge Visual must not be the BadgeView object or one of its parents. Disabling it would stop badge updates.", MessageType.Error);
            else if (!visual.transform.IsChildOf(view.transform))
                EditorGUILayout.HelpBox("Badge Visual must be a child of this BadgeView object.", MessageType.Error);

            var label = serializedObject.FindProperty("countLabel").objectReferenceValue as Component;
            if (label != null && visual != null && !label.transform.IsChildOf(visual.transform))
                EditorGUILayout.HelpBox("Count Label must be inside Badge Visual.", MessageType.Error);

            BadgeCatalog catalog = BadgeEditorUtility.DefaultCatalog;
            if (catalog != null && !string.IsNullOrEmpty(view.Key))
            {
                try
                {
                    if (Array.IndexOf(BadgeCatalog.GetAllKeys(catalog.Paths), view.Key) < 0)
                        EditorGUILayout.HelpBox("Missing badge key: " + view.Key + ". Select an existing key or restore it in BadgeCatalog.", MessageType.Error);
                }
                catch (Exception exception) { EditorGUILayout.HelpBox(exception.Message, MessageType.Error); }
            }

            if (mode.enumValueIndex != (int)BadgeDisplayMode.Dot &&
                serializedObject.FindProperty("countLabel").objectReferenceValue == null)
                EditorGUILayout.HelpBox("Number modes need a TextMeshPro count label. Add a non-interactive TMP label inside the visual and assign it here.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(visual != null || !(view.transform is RectTransform)))
                if (GUILayout.Button("Create Dot Visual")) BadgeViewMenu.CreateDot(view);
        }
    }

    internal static class BadgeViewMenu
    {
        [MenuItem("GameObject/UI/FrameWork/Add Badge", false, 2100)]
        private static void AddBadge(MenuCommand command)
        {
            GameObject selected = command.context as GameObject ?? Selection.activeGameObject;
            if (selected == null || !(selected.transform is RectTransform))
            {
                EditorUtility.DisplayDialog("Add Badge", "Select a UI button or another RectTransform first.", "OK");
                return;
            }

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add Badge");
            BadgeView view = selected.GetComponent<BadgeView>();
            if (view == null) view = Undo.AddComponent<BadgeView>(selected);
            var serialized = new SerializedObject(view);
            if (serialized.FindProperty("visualRoot").objectReferenceValue == null) CreateDot(view);
            Selection.activeGameObject = selected;
            Undo.CollapseUndoOperations(undoGroup);
        }

        internal static void CreateDot(BadgeView view)
        {
            var dot = new GameObject("Badge Dot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            Undo.RegisterCreatedObjectUndo(dot, "Create Badge Dot");
            Undo.SetTransformParent(dot.transform, view.transform, "Parent Badge Dot");
            var rect = (RectTransform)dot.transform;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-4f, -4f);
            rect.sizeDelta = new Vector2(18f, 18f);
            var image = dot.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            image.color = new Color(1f, 0.16f, 0.18f, 1f);
            image.raycastTarget = false;
            image.preserveAspect = true;
            dot.GetComponent<LayoutElement>().ignoreLayout = true;
            var serialized = new SerializedObject(view);
            serialized.FindProperty("visualRoot").objectReferenceValue = dot;
            serialized.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(view);
            EditorUtility.SetDirty(view);
        }
    }
}
