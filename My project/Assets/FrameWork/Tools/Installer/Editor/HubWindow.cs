using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class HubWindow : EditorWindow
    {
        readonly HashSet<string> selected = new HashSet<string>();
        Hub.Entry[] plan;
        int tab;
        readonly AgentPanel agents = new AgentPanel();
        readonly SkillPanel skills = new SkillPanel();
        readonly DevelopmentPanel development = new DevelopmentPanel();
        readonly CodingPanel coding = new CodingPanel();
        string report;
        Vector2 scroll;

        [MenuItem("Tools/FrameWork/Framework Hub")]
        public static void Open() => GetWindow<HubWindow>("Framework Hub").Refresh();

        void Refresh()
        {
            selected.Clear();
            plan = Hub.Plan();
            var scan = Hub.Scan();
            int conflicts = plan.Count(e => e.action == "Conflict");
            int missing = plan.Count(e => e.action == "Create");
            report = string.Join("\n", new[] { scan.unity + " / " + scan.platform + " / " + scan.pipeline + " / " + scan.input,
                $"Đã có {plan.Length - missing - conflicts}/{plan.Length}   Có thể tạo {missing}   Xung đột {conflicts}",
                "v" + Hub.Read().version + "   " + string.Join(", ", Hub.Installed()) }.Concat(Hub.Dependencies(scan)));
        }

        void OnGUI()
        {
            tab = GUILayout.Toolbar(tab,new[] { "Project", "Coding Rules", "AI Agents", "AI Development", "AI Skills" });
            if (tab == 4) { skills.Draw(); return; }
            if (tab == 3) { development.Draw(); return; }
            if (tab == 2) { agents.Draw(); return; }
            if (tab == 1) { coding.Draw(); return; }
            if (GUILayout.Button("Quét lại") || plan == null) Refresh();
            EditorGUILayout.HelpBox(report, MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (string item in new[] { "Game Generator", "Module Dashboard" })
                    if (GUILayout.Button(item)) EditorApplication.ExecuteMenuItem("Tools/FrameWork/" + item);
                if (System.Type.GetType("FrameWork.PrefabFactory, FrameWork.Features.Editor") != null &&
                    GUILayout.Button("Prefab Factory"))
                    EditorApplication.ExecuteMenuItem("Tools/FrameWork/Prefab Factory");
                if (System.Type.GetType("FrameWork.BalanceWindow, FrameWork.Features.Editor") != null &&
                    GUILayout.Button("Balance Simulator"))
                    EditorApplication.ExecuteMenuItem("Tools/FrameWork/Game Balance Simulator");
            }
            using (new EditorGUILayout.HorizontalScope())
                foreach (string item in new[] { "Game Data Editor", "Config Validator" })
                    if (GUILayout.Button(item)) EditorApplication.ExecuteMenuItem("Tools/FrameWork/" + item);
            using (new EditorGUILayout.HorizontalScope())
                foreach (string item in new[] { "Health Check", "Repair References", "AI Documentation", "Installer" })
                    if (GUILayout.Button(item)) EditorApplication.ExecuteMenuItem("Tools/FrameWork/" + item);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var e in plan)
            {
                if (e.action == "Create")
                {
                    if (EditorGUILayout.ToggleLeft("Tạo " + e.name + "   " + e.path, selected.Contains(e.name))) selected.Add(e.name);
                    else selected.Remove(e.name);
                }
                else if (e.existing && e.action == "Reuse") EditorGUILayout.ObjectField(e.name, e.existing, e.type, true);
                else EditorGUILayout.LabelField(e.name, e.action);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.HelpBox("Chỉ chọn phần cần tạo. Kiểm tra cấu hình và reference gameplay trước khi lưu scene.", MessageType.Info);
            using (new EditorGUI.DisabledScope(selected.Count == 0))
                if (GUILayout.Button("Auto Setup") && EditorUtility.DisplayDialog("Tạo trong scene hiện tại hoặc Assets/FrameWork.Generated",
                    string.Join("\n", selected), "Áp dụng", "Hủy"))
                {
                    Hub.Apply(selected.ToArray());
                    Refresh();
                }
        }
    }
}
