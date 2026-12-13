using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomPropertyDrawer(typeof(ConditionRule))]
    internal sealed class ConditionRuleDrawer : PropertyDrawer
    {
        private static bool NeedsKey(ConditionSource source) =>
            source != ConditionSource.Hour && source != ConditionSource.Weekday;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var source = (ConditionSource)property.FindPropertyRelative("Source").enumValueIndex;
            int rows = source == ConditionSource.Group ? 2 : NeedsKey(source) ? 4 : 3;
            return rows * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            void Field(string name, string title)
            {
                var item = property.FindPropertyRelative(name);
                EditorGUI.PropertyField(position, item, new GUIContent(title, item.tooltip));
                position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            }

            var source = (ConditionSource)property.FindPropertyRelative("Source").enumValueIndex;
            Field("Source", "Nguồn dữ liệu");
            if (source == ConditionSource.Group) Field("Group", "Nhóm con");
            else
            {
                if (NeedsKey(source)) Field("Key", "Mã cần kiểm tra");
                Field("Comparison", "Phép so sánh");
                Field("Value", "Ngưỡng");
            }
            EditorGUI.EndProperty();
        }
    }
}
