using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomPropertyDrawer(typeof(FeedbackEntry))]
    internal sealed class FeedbackEntryDrawer : PropertyDrawer
    {
        private const float HelpMinimumHeight = 38f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            foreach (string name in VisibleFields(property))
                height += Height(property.FindPropertyRelative(name)) + EditorGUIUtility.standardVerticalSpacing;
            string message = Help(property, out _);
            if (!string.IsNullOrEmpty(message))
                height += HelpHeight(message, EditorGUIUtility.currentViewWidth - 70f) + EditorGUIUtility.standardVerticalSpacing;
            return height + EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var enabled = property.FindPropertyRelative("Enabled");
            var type = property.FindPropertyRelative("Type");
            string title = property.FindPropertyRelative("Label").stringValue;
            if (string.IsNullOrWhiteSpace(title)) title = label.text;
            string kind = type.hasMultipleDifferentValues ? "Nhiều loại" : type.enumDisplayNames[type.enumValueIndex];
            string suffix = enabled.boolValue ? "" : " (Tắt)";
            float delay = property.FindPropertyRelative("Delay").floatValue;
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded,
                new GUIContent(title + " — " + kind + " · " + delay.ToString("0.##") + "s" + suffix, label.tooltip), true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                foreach (string name in VisibleFields(property))
                {
                    var child = property.FindPropertyRelative(name);
                    row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                    row.height = Height(child);
                    bool editable = name == "Enabled" || name == "Label" || name == "Type" ||
                        enabled.boolValue || enabled.hasMultipleDifferentValues;
                    using (new EditorGUI.DisabledScope(!editable))
                        EditorGUI.PropertyField(row, child, new GUIContent(child.displayName, child.tooltip), true);
                }
                string message = Help(property, out MessageType severity);
                if (!string.IsNullOrEmpty(message))
                {
                    row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                    row = EditorGUI.IndentedRect(row);
                    row.height = HelpHeight(message, row.width);
                    EditorGUI.HelpBox(row, message, severity);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }

        private static float Height(SerializedProperty property) =>
            EditorGUI.GetPropertyHeight(property, new GUIContent(property.displayName, property.tooltip), true);

        private static float HelpHeight(string text, float width) =>
            Mathf.Max(HelpMinimumHeight, EditorStyles.helpBox.CalcHeight(new GUIContent(text), Mathf.Max(120f, width)));

        private static IEnumerable<string> VisibleFields(SerializedProperty entry)
        {
            yield return "Label";
            yield return "Enabled";
            yield return "Type";
            yield return "Delay";
            var type = entry.FindPropertyRelative("Type");
            if (type.hasMultipleDifferentValues) yield break;
            switch ((FeedbackType)type.enumValueIndex)
            {
                case FeedbackType.Audio:
                    yield return "Clip";
                    yield return "Volume";
                    yield return "Pitch";
                    break;
                case FeedbackType.Tween:
                    yield return "Tween";
                    break;
                case FeedbackType.Vfx:
                    yield return "VfxMode";
                    var mode = entry.FindPropertyRelative("VfxMode");
                    if (mode.hasMultipleDifferentValues) yield break;
                    bool placed = mode.enumValueIndex == (int)FeedbackVfxMode.Placed;
                    bool setActive = false;
                    if (placed)
                    {
                        yield return "PlacedMode";
                        var placedMode = entry.FindPropertyRelative("PlacedMode");
                        if (placedMode.hasMultipleDifferentValues) yield break;
                        setActive = placedMode.enumValueIndex == (int)FeedbackPlacedMode.SetActive;
                        yield return setActive ? "PlacedObject" : "PlacedVfx";
                    }
                    else
                    {
                        yield return mode.enumValueIndex == (int)FeedbackVfxMode.Pool ? "Pool" : "Prefab";
                        yield return "Anchor";
                        yield return "PositionOffset";
                        yield return "RotationOffset";
                        yield return "FollowAnchor";
                    }
                    if (setActive) yield return "Duration";
                    else
                    {
                        yield return "EndMode";
                        var end = entry.FindPropertyRelative("EndMode");
                        if (!end.hasMultipleDifferentValues)
                            yield return end.enumValueIndex == (int)FeedbackVfxEnd.Duration ? "Duration" : "MaxLifetime";
                    }
                    break;
                case FeedbackType.Haptic:
                    yield return "Haptic";
                    break;
                case FeedbackType.Event:
                    yield return "Action";
                    break;
            }
        }

        private static string Help(SerializedProperty entry, out MessageType severity)
        {
            severity = MessageType.Info;
            var type = entry.FindPropertyRelative("Type");
            if (type.hasMultipleDifferentValues)
                return "Các entry đang chọn khác loại. Chọn cùng Type để sửa cấu hình riêng.";
            if (!entry.FindPropertyRelative("Enabled").boolValue) return null;
            float delay = entry.FindPropertyRelative("Delay").floatValue;
            if (!Finite(delay) || delay < 0) return Warning("Delay phải hữu hạn và không âm.", out severity);
            switch ((FeedbackType)type.enumValueIndex)
            {
                case FeedbackType.Audio:
                    if (Missing(entry, "Clip")) return Warning("Chưa gán Clip. Cần AudioManager và nguồn SFX trong scene.", out severity);
                    break;
                case FeedbackType.Tween:
                    if (Missing(entry, "Tween")) return Warning("Chưa gán TweenAnimator cần chạy.", out severity);
                    break;
                case FeedbackType.Vfx:
                    var mode = entry.FindPropertyRelative("VfxMode");
                    if (mode.hasMultipleDifferentValues) return "Chọn cùng Vfx Mode để sửa cấu hình VFX.";
                    bool placed = mode.enumValueIndex == (int)FeedbackVfxMode.Placed;
                    if (placed && entry.FindPropertyRelative("PlacedMode").hasMultipleDifferentValues)
                        return "Chọn cùng Placed Mode để sửa cấu hình object đặt sẵn.";
                    bool setActive = placed && entry.FindPropertyRelative("PlacedMode").enumValueIndex == (int)FeedbackPlacedMode.SetActive;
                    string reference = placed ? (setActive ? "PlacedObject" : "PlacedVfx") :
                        mode.enumValueIndex == (int)FeedbackVfxMode.Pool ? "Pool" : "Prefab";
                    if (Missing(entry, reference)) return Warning("Chưa gán " + reference + ". Prefab/Placed Particles cần FeedbackVfx; Pool cần FeedbackVfxPool.", out severity);
                    var assigned = entry.FindPropertyRelative(reference);
                    if (!assigned.hasMultipleDifferentValues)
                    {
                        var assignedComponent = assigned.objectReferenceValue as Component;
                        var assignedObject = assigned.objectReferenceValue as GameObject;
                        GameObject target = assignedObject != null ? assignedObject : assignedComponent != null ? assignedComponent.gameObject : null;
                        if (target != null)
                        {
                            bool inScene = target.scene.IsValid();
                            if (mode.enumValueIndex == (int)FeedbackVfxMode.Instantiate && inScene)
                                return Warning("Instantiate cần prefab asset từ Project, không dùng object trong scene.", out severity);
                            if ((placed || mode.enumValueIndex == (int)FeedbackVfxMode.Pool) && !inScene)
                                return Warning(reference + " cần tham chiếu object trong scene, không phải prefab asset.", out severity);
                            if (placed)
                            {
                                if (setActive)
                                {
                                    foreach (var selected in entry.serializedObject.targetObjects)
                                    {
                                        var owner = selected as Feedback;
                                        if (owner != null && owner.transform.IsChildOf(target.transform))
                                            return Warning("Placed Object không được là chính Feedback hoặc object cha của nó.", out severity);
                                    }
                                }
                                if (target.transform.parent != null && !target.transform.parent.gameObject.activeInHierarchy)
                                    return Warning("Object cha của VFX hiện đang tắt. Bật riêng target không làm nó hiển thị; cần bật object cha trước khi phát.", out severity);
                            }
                        }
                    }
                    if (!setActive && entry.FindPropertyRelative("EndMode").hasMultipleDifferentValues)
                        return "Chọn cùng End Mode để sửa thời gian kết thúc hiệu ứng.";
                    string timeField = setActive || entry.FindPropertyRelative("EndMode").enumValueIndex == (int)FeedbackVfxEnd.Duration ? "Duration" : "MaxLifetime";
                    float duration = entry.FindPropertyRelative(timeField).floatValue;
                    if (!Finite(duration) || duration <= 0) return Warning(timeField + " phải hữu hạn và lớn hơn 0.", out severity);
                    if (!setActive && entry.FindPropertyRelative("EndMode").enumValueIndex == (int)FeedbackVfxEnd.ParticlesFinished)
                        return "Particles Finished dành cho particle không lặp. Particle lặp cần chọn Duration. Max Lifetime giới hạn thời gian chờ. Placed VFX đang được Feedback khác sử dụng sẽ bị bỏ qua.";
                    if (setActive)
                        return "Object nên tắt ban đầu. Kết thúc hoặc Stop khôi phục activeSelf ban đầu; không hoàn tác hành động do script đã chạy. Target đang được Feedback khác sử dụng sẽ bị bỏ qua.";
                    break;
            }
            return null;
        }

        private static bool Missing(SerializedProperty entry, string name)
        {
            var value = entry.FindPropertyRelative(name);
            return !value.hasMultipleDifferentValues && value.objectReferenceValue == null;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static string Warning(string text, out MessageType severity) { severity = MessageType.Warning; return text; }
    }
}
