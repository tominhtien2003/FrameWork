using System;
using FrameWork.Badges;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor.Badges
{
    [CustomEditor(typeof(BadgeCatalog))]
    internal sealed class BadgeCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("Enter leaf paths such as Task/Daily. Parent keys such as Task are created automatically.", MessageType.Info);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("paths"), new GUIContent("Paths", "Thêm key lá như Task/Daily; key cha Task được tạo tự động."), true);
            serializedObject.ApplyModifiedProperties();

            var catalog = (BadgeCatalog)target;
            bool valid = true;
            try
            {
                string[] keys = BadgeCatalog.GetAllKeys(catalog.Paths);
                BadgeEditorUtility.BuildKeysSource(catalog.Paths);
                EditorGUILayout.LabelField("Keys including parents", keys.Length.ToString());
            }
            catch (Exception exception)
            {
                valid = false;
                EditorGUILayout.HelpBox(exception.Message, MessageType.Error);
            }

            bool isDefault = catalog == BadgeEditorUtility.DefaultCatalog;
            if (!isDefault)
                EditorGUILayout.HelpBox("The automatic Badge API and key dropdown use Resources/BadgeCatalog. This asset can still create an independent BadgeService.", MessageType.Warning);
            EditorGUILayout.HelpBox("After editing paths, generate keys. Renamed or deleted keys remain visible as Missing in BadgeView inspectors until reassigned.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!valid || !isDefault || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button(new GUIContent("Generate Keys", "Sinh hằng số trong Assets/FrameWork/Badges/Generated/BadgeKeys.cs từ catalog mặc định.")))
                {
                    AssetDatabase.SaveAssets();
                    BadgeEditorUtility.GenerateKeys(catalog);
                }
        }
    }
}
