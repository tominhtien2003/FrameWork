using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomPropertyDrawer(typeof(TransformTweenTrack))]
    internal sealed class TransformTweenTrackDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (!property.isExpanded) return EditorGUIUtility.singleLineHeight;
            float height = EditorGUIUtility.singleLineHeight;
            foreach (string name in new[] { "Enabled", "Property", "Target", "FromCurrent", "Relative", "To", "Delay", "Duration", "Ease" })
                height += FieldHeight(property, name) + EditorGUIUtility.standardVerticalSpacing;
            if (UsesLocalSpace(property))
                height += FieldHeight(property, "LocalSpace") + EditorGUIUtility.standardVerticalSpacing;
            if (!property.FindPropertyRelative("FromCurrent").boolValue)
                height += FieldHeight(property, "From") + EditorGUIUtility.standardVerticalSpacing;
            return height + 2 * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            string type = property.FindPropertyRelative("Property").enumDisplayNames[property.FindPropertyRelative("Property").enumValueIndex];
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded,
                new GUIContent(label.text + " — " + type, label.tooltip), true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                Draw(ref row, property, "Enabled");
                using (new EditorGUI.DisabledScope(!property.FindPropertyRelative("Enabled").boolValue))
                {
                    Draw(ref row, property, "Property");
                    Draw(ref row, property, "Target");
                    if (UsesLocalSpace(property))
                        Draw(ref row, property, "LocalSpace");
                    DrawAxes(ref row, property);
                    Draw(ref row, property, "FromCurrent");
                    if (!property.FindPropertyRelative("FromCurrent").boolValue) Draw(ref row, property, "From");
                    Draw(ref row, property, "Relative");
                    Draw(ref row, property, "To");
                    Draw(ref row, property, "Delay");
                    Draw(ref row, property, "Duration");
                    Draw(ref row, property, "Ease");
                    DrawCaptureButtons(ref row, property);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }

        private static bool UsesLocalSpace(SerializedProperty property)
        {
            int value = property.FindPropertyRelative("Property").enumValueIndex;
            return value == (int)TransformTweenProperty.Position || value == (int)TransformTweenProperty.Rotation;
        }

        private static void Draw(ref Rect row, SerializedProperty parent, string name)
        {
            var child = parent.FindPropertyRelative(name);
            NextRow(ref row, FieldHeight(parent, name));
            EditorGUI.PropertyField(row, child, new GUIContent(child.displayName, child.tooltip));
        }

        private static float FieldHeight(SerializedProperty parent, string name)
        {
            var child = parent.FindPropertyRelative(name);
            return EditorGUI.GetPropertyHeight(child, new GUIContent(child.displayName, child.tooltip), true);
        }

        private static void NextRow(ref Rect row, float height)
        {
            row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
            row.height = height;
        }

        private static void DrawAxes(ref Rect row, SerializedProperty parent)
        {
            NextRow(ref row, EditorGUIUtility.singleLineHeight);
            Rect content = EditorGUI.PrefixLabel(row, new GUIContent("Axes", "Chỉ tạo animation trên các trục được chọn. Các trục còn lại giữ giá trị hiện tại của target."));
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            float width = content.width / 3;
            for (int index = 0; index < 3; index++)
            {
                string axisName = "XYZ"[index].ToString();
                var axis = parent.FindPropertyRelative("Animate" + axisName);
                var axisRect = new Rect(content.x + width * index, content.y, width, content.height);
                var axisLabel = new GUIContent(axisName, axis.tooltip);
                EditorGUI.BeginProperty(axisRect, axisLabel, axis);
                bool previousMixed = EditorGUI.showMixedValue;
                EditorGUI.showMixedValue = axis.hasMultipleDifferentValues;
                EditorGUI.BeginChangeCheck();
                bool selected = EditorGUI.ToggleLeft(axisRect, axisLabel, axis.boolValue);
                if (EditorGUI.EndChangeCheck()) axis.boolValue = selected;
                EditorGUI.showMixedValue = previousMixed;
                EditorGUI.EndProperty();
            }
            EditorGUI.indentLevel = indent;
        }

        private static void DrawCaptureButtons(ref Rect row, SerializedProperty parent)
        {
            NextRow(ref row, EditorGUIUtility.singleLineHeight);
            Rect content = EditorGUI.IndentedRect(row);
            float width = (content.width - 4) * 0.5f;
            bool unavailable = parent.serializedObject.isEditingMultipleObjects ||
                Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || AnimationMode.InAnimationMode();
            string unavailableReason = "Chỉ Capture khi chọn một TweenAnimator trong Edit Mode và không có Preview/AnimationMode đang chạy.";
            bool relativeFromCurrent = parent.FindPropertyRelative("Relative").boolValue && parent.FindPropertyRelative("FromCurrent").boolValue;
            using (new EditorGUI.DisabledScope(unavailable))
            {
                if (GUI.Button(new Rect(content.x, content.y, width, content.height), new GUIContent("Capture From",
                    unavailable ? unavailableReason : "Lấy giá trị hiện tại của target làm From và tắt From Current. Không di chuyển target. Sau đó kéo target đến điểm cuối và nhấn Capture To.")))
                    Capture(parent, true);
                using (new EditorGUI.DisabledScope(relativeFromCurrent))
                {
                    string tooltip = unavailable ? unavailableReason : relativeFromCurrent
                        ? "Khi bật Relative, hãy Capture From trước để có điểm gốc, sau đó kéo target đến điểm cuối và Capture To."
                        : "Lấy giá trị hiện tại của target làm To. Nếu bật Relative, lưu độ lệch so với From. Rotation tương đối lấy góc ngắn nhất; nhập To thủ công nếu muốn xoay nhiều vòng. Không di chuyển target.";
                    if (GUI.Button(new Rect(content.x + width + 4, content.y, width, content.height), new GUIContent("Capture To", tooltip)))
                        Capture(parent, false);
                }
            }
        }

        private static void Capture(SerializedProperty parent, bool captureFrom)
        {
            var serialized = parent.serializedObject;
            string path = parent.propertyPath;
            serialized.ApplyModifiedProperties();
            var track = serialized.FindProperty(path);
            var owner = serialized.targetObject as TweenAnimator;
            if (track == null || owner == null) return;
            var target = track.FindPropertyRelative("Target").objectReferenceValue as Transform;
            if (target == null) target = owner.transform;
            var property = (TransformTweenProperty)track.FindPropertyRelative("Property").enumValueIndex;
            bool local = track.FindPropertyRelative("LocalSpace").boolValue;
            Vector3 current;
            switch (property)
            {
                case TransformTweenProperty.AnchoredPosition:
                    if (!(target is RectTransform rect)) return;
                    current = rect.anchoredPosition3D;
                    break;
                case TransformTweenProperty.Position: current = local ? target.localPosition : target.position; break;
                case TransformTweenProperty.Rotation: current = local ? target.localEulerAngles : target.eulerAngles; break;
                default: current = target.localScale; break;
            }
            if (captureFrom)
            {
                track.FindPropertyRelative("From").vector3Value = current;
                track.FindPropertyRelative("FromCurrent").boolValue = false;
            }
            else
            {
                if (track.FindPropertyRelative("Relative").boolValue)
                {
                    Vector3 from = track.FindPropertyRelative("From").vector3Value;
                    current = property == TransformTweenProperty.Rotation
                        ? new Vector3(Mathf.DeltaAngle(from.x, current.x), Mathf.DeltaAngle(from.y, current.y), Mathf.DeltaAngle(from.z, current.z))
                        : current - from;
                }
                track.FindPropertyRelative("To").vector3Value = current;
            }
            serialized.ApplyModifiedProperties();
            GUI.changed = true;
        }
    }
}
