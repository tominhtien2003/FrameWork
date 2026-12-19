using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class ModuleDashboard : EditorWindow
    {
        readonly HashSet<string> selected = new HashSet<string>();
        Hub.Manifest manifest;
        string[] installed, plan;
        readonly Dictionary<string,string[]> blockers = new Dictionary<string,string[]>();
        Vector2 scroll;
        bool upgrade;
        string impact;
        DependencyGraph graph;

        void Analyze()
        {
            graph ??= DependencyGraph.Scan();
            impact = graph.Report(manifest.groups.Where(g => selected.Contains(g.id)).Select(g => g.assembly).ToArray());
        }

        public static string[] Preview(params string[] groups) => Hub.Resolve(groups);

        public static string[] Blockers(string group, params string[] installed)
        {
            Hub.Resolve(group);
            return installed.Distinct().Where(id => id != group && Hub.Resolve(id).Contains(group)).ToArray();
        }

        [MenuItem("Tools/FrameWork/Module Dashboard")]
        public static void Open() => GetWindow<ModuleDashboard>("Modules").Refresh();

        void Refresh()
        {
            graph = null;
            impact = null;
            manifest = Hub.Read();
            installed = Hub.Installed();
            selected.IntersectWith(manifest.groups.Select(g => g.id));
            blockers.Clear();
            foreach (var id in installed) blockers[id] = Blockers(id, installed);
            plan = Preview(selected.ToArray());
        }

        void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }

        void OnGUI()
        {
            if (GUILayout.Button("Quét module") || manifest == null) Refresh();
            using var view = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = view.scrollPosition;
            GUILayout.Label("Catalog " + manifest.version + " · Phụ thuộc trực tiếp", EditorStyles.boldLabel);
            foreach (var g in manifest.groups)
            {
                using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                bool before = selected.Contains(g.id);
                bool after = EditorGUILayout.ToggleLeft(g.id + (installed.Contains(g.id) ? " (đã cài)" : ""), before);
                if (after != before)
                {
                    impact = null;
                    if (after) selected.Add(g.id); else selected.Remove(g.id);
                    plan = Preview(selected.ToArray());
                }
                GUILayout.Label(g.assembly + "    " + string.Join(", ", g.packages), EditorStyles.wordWrappedLabel);
                foreach (var parent in g.requires) GUILayout.Label("    └─ " + parent);
                if (blockers.TryGetValue(g.id, out var users))
                {
                    using (new EditorGUI.DisabledScope(users.Length > 0))
                        if (GUILayout.Button("Xem ảnh hưởng khi gỡ " + g.id))
                            EditorUtility.DisplayDialog(g.id, "Không có module phụ thuộc trong catalog. Kiểm tra mã game, scene và prefab trước khi gỡ thủ công. Assembly bị ảnh hưởng: " + g.assembly, "OK");
                    if (users.Length > 0) GUILayout.Label("Chặn gỡ vì " + string.Join(", ", users));
                }
            }
            if (GUILayout.Button(selected.Count == 0 ? "Dependency Graph · Tất cả assembly" : "Impact Analysis · Nhóm đã chọn"))
                Analyze();
            if (GUILayout.Button("Phân tích script trong Project"))
            {
                var files = Selection.assetGUIDs.Select(AssetDatabase.GUIDToAssetPath).ToArray();
                graph ??= DependencyGraph.Scan();
                impact = files.Length == 0 ? "Chọn script trong Project." : graph.Report(files);
            }
            if (impact != null)
            {
                EditorGUILayout.HelpBox(impact, MessageType.Info);
                if (GUILayout.Button("Sao chép báo cáo")) EditorGUIUtility.systemCopyBuffer = impact;
            }
            upgrade = EditorGUILayout.ToggleLeft("Cập nhật và sao lưu", upgrade);
            EditorGUILayout.HelpBox("Thứ tự cài gồm phụ thuộc: " + string.Join(", ", plan) +
                "\nĐối chiếu với project đang mở. Dùng Xem trước trong Installer để kiểm tra project đích.", MessageType.Info);
#if UNITY_EDITOR_WIN
            using (new EditorGUI.DisabledScope(plan.Length == 0 || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Mở Installer với các nhóm trên")) InstallerWindow.Configure(plan, upgrade);
#endif
            GUILayout.Label("Runtime Inspector", EditorStyles.boldLabel);
            if (!Application.isPlaying) { GUILayout.Label("Bấm Play để xem dịch vụ."); return; }
            foreach (var c in Hub.Components())
            {
                if (c.GetType().FullName != "FrameWork.GameBootstrap") continue;
                GUILayout.Label(c.name + " · " + c.GetType().GetProperty("State")?.GetValue(c));
                using var data = new SerializedObject(c);
                var services = data.FindProperty("services");
                if (services == null) continue;
                for (int i = 0; i < services.arraySize; i++)
                {
                    var service = services.GetArrayElementAtIndex(i).objectReferenceValue as MonoBehaviour;
                    string state = !service ? "Thiếu" : service.isActiveAndEnabled ? "Bật" : "Tắt";
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.ObjectField(state, service, typeof(MonoBehaviour), true);
                }
            }
        }
    }
}
