using FrameWork.Badges;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor.Badges
{
    internal sealed class BadgeDebuggerWindow : EditorWindow
    {
        private Vector2 scroll;
        private string filter = "";

        [MenuItem("Tools/FrameWork/Badges/Debugger")]
        private static void Open() => GetWindow<BadgeDebuggerWindow>("Badge Debugger");

        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to inspect the default BadgeService. Independent service instances are not shown.", MessageType.Info);
                if (GUILayout.Button("Open Catalog")) BadgeEditorUtility.SetupCatalog();
                return;
            }

            if (BadgeEditorUtility.DefaultCatalog == null)
            {
                EditorGUILayout.HelpBox("No Resources/BadgeCatalog found. Run Setup Catalog first.", MessageType.Warning);
                return;
            }
            BadgeService service = Badge.Service;
            filter = EditorGUILayout.TextField("Filter", filter);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Key", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Self", EditorStyles.boldLabel, GUILayout.Width(60f));
            EditorGUILayout.LabelField("Total", EditorStyles.boldLabel, GUILayout.Width(60f));
            EditorGUILayout.LabelField("Active", EditorStyles.boldLabel, GUILayout.Width(45f));
            EditorGUILayout.EndHorizontal();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (string key in service.Keys)
            {
                if (!string.IsNullOrEmpty(filter) && key.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                BadgeState state = service.GetState(key);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(key);
                EditorGUILayout.LabelField(state.SelfCount.ToString(), GUILayout.Width(60f));
                EditorGUILayout.LabelField(state.TotalCount.ToString(), GUILayout.Width(60f));
                EditorGUILayout.LabelField(state.IsActive ? "Yes" : "No", GUILayout.Width(45f));
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
