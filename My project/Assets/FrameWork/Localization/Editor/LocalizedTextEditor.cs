using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomEditor(typeof(LocalizedText))]
    [CanEditMultipleObjects]
    internal sealed class LocalizedTextEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!GUILayout.Button("Chọn key dịch")) return;

            LocalizationTable table = Resources.Load<LocalizationTable>(LocalizationTable.ResourceName);
            var keys = new SortedSet<string>(StringComparer.Ordinal);
            if (table != null)
            {
                foreach (LocalizationTable.Language language in table.languages)
                {
                    if (language == null) continue;
                    foreach (LocalizationTable.Entry entry in language.entries)
                    {
                        if (!string.IsNullOrWhiteSpace(entry.key)) keys.Add(entry.key);
                    }
                }
            }

            var menu = new GenericMenu();
            if (keys.Count == 0)
                menu.AddDisabledItem(new GUIContent("Chưa có key trong bảng dịch"));
            else
            {
                SerializedProperty property = serializedObject.FindProperty("key");
                UnityEngine.Object[] selected = targets;
                foreach (string key in keys)
                {
                    bool checkedKey = !property.hasMultipleDifferentValues && property.stringValue == key;
                    menu.AddItem(new GUIContent(key), checkedKey, () =>
                    {
                        using var labels = new SerializedObject(selected);
                        labels.FindProperty("key").stringValue = key;
                        labels.ApplyModifiedProperties();
                    });
                }
            }
            menu.ShowAsContext();
        }
    }
}
