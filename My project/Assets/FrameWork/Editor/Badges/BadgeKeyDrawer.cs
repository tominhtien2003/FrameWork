using System;
using System.Collections.Generic;
using FrameWork.Badges;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor.Badges
{
    [CustomPropertyDrawer(typeof(BadgeKeyAttribute))]
    internal sealed class BadgeKeyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            try
            {
                if (property.propertyType != SerializedPropertyType.String)
                {
                    EditorGUI.PropertyField(position, property, label);
                    return;
                }

                BadgeCatalog catalog = BadgeEditorUtility.DefaultCatalog;
                if (catalog == null)
                {
                    Rect fieldRect = position;
                    fieldRect.width -= 66f;
                    EditorGUI.PropertyField(fieldRect, property, label);
                    Rect buttonRect = position;
                    buttonRect.xMin = fieldRect.xMax + 4f;
                    if (GUI.Button(buttonRect, "Setup")) BadgeEditorUtility.SetupCatalog();
                    return;
                }

                string[] keys;
                try { keys = BadgeCatalog.GetAllKeys(catalog.Paths); }
                catch (Exception) { EditorGUI.PropertyField(position, property, label); return; }
                var options = new List<GUIContent> { new GUIContent("None") };
                int selected = 0;
                for (int i = 0; i < keys.Length; i++)
                {
                    options.Add(new GUIContent(keys[i]));
                    if (keys[i] == property.stringValue) selected = i + 1;
                }
                bool missing = selected == 0 && !string.IsNullOrEmpty(property.stringValue);
                if (missing)
                {
                    selected = options.Count;
                    options.Add(new GUIContent("Missing: " + property.stringValue));
                }
                EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
                EditorGUI.BeginChangeCheck();
                int next = EditorGUI.Popup(position, label, selected, options.ToArray());
                if (EditorGUI.EndChangeCheck())
                {
                    if (next == 0) property.stringValue = "";
                    else if (next <= keys.Length) property.stringValue = keys[next - 1];
                }
                EditorGUI.showMixedValue = false;
            }
            finally { EditorGUI.EndProperty(); }
        }
    }
}
