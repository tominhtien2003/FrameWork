using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    internal sealed class AgentPanel
    {
        enum Preset { MobileGame, Core, Gameplay, Release, Custom }
        Preset preset;
        readonly HashSet<string> selected = new HashSet<string>(Hub.AgentNames);
        Dictionary<string,string> catalog;
        Hub.AgentPlan plan;
        bool auto = true;
        string status;
        Vector2 scroll;

        void Set(Preset value)
        {
            preset = value;
            if (value == Preset.Custom) return;
            selected.Clear();
            selected.UnionWith(Hub.AgentNames.Take(4));
            if (value == Preset.MobileGame) selected.UnionWith(Hub.AgentNames);
            if (value == Preset.Gameplay) selected.UnionWith(new[] { "game_designer","gameplay_engineer",
                "framework_reuse_agent","game_feel_designer","bug_investigator","game_balance_engineer" });
            if (value == Preset.Release) selected.UnionWith(new[] { "technical_artist","build_engineer","data_engineer" });
        }

        Hub.AgentPlan Inspect() => Hub.PreviewAgents(Path.GetDirectoryName(Application.dataPath), selected.ToArray(),auto);

        public void Draw()
        {
            catalog ??= Hub.AgentCatalog();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Cài vào .codex/agents của project Unity. Preset chỉ chọn vai trò cần cài hoặc cập nhật; không gỡ vai trò đã cài. Mở Codex tại thư mục Unity này sau khi cài.",MessageType.Info);
            EditorGUI.BeginChangeCheck();
            var next = (Preset)EditorGUILayout.EnumPopup("Preset",preset);
            if (next != preset) Set(next);
            auto = EditorGUILayout.ToggleLeft("Cập nhật bảng phân công của Lead trong AGENTS.md",auto);
            foreach (string id in Hub.AgentNames)
            {
                bool enabled = selected.Contains(id);
                bool value = EditorGUILayout.ToggleLeft(id,enabled,EditorStyles.boldLabel);
                if (value != enabled)
                {
                    preset = Preset.Custom;
                    if (value) selected.Add(id); else selected.Remove(id);
                }
                EditorGUILayout.LabelField(catalog[id].Split('\n')[1].Substring(14).Trim('"'), EditorStyles.wordWrappedMiniLabel);
            }
            if (EditorGUI.EndChangeCheck()) { plan = null; status = ""; }
            try
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Validate"))
                    {
                        plan = null;
                        var check = Inspect();
                        status = check.Changes == 0 ? "Đã đồng bộ" : string.Join("\n",check.Actions);
                    }
                    if (GUILayout.Button("Preview"))
                    {
                        plan = null;
                        plan = Inspect();
                        status = plan.Changes + " file thay đổi";
                    }
                    using (new EditorGUI.DisabledScope(plan == null || plan.Changes == 0))
                        if (GUILayout.Button("Install / Update") && EditorUtility.DisplayDialog("AI Agents",
                            "Áp dụng " + plan.Changes + " file theo preview? File thay thế được sao lưu trong .ai/AgentBackup-*.", "Áp dụng","Hủy"))
                        {
                            plan.Apply();
                            status = "Đã ghi cấu hình. Mở phiên Codex mới để kiểm tra agent.";
                            plan = null;
                        }
                }
            }
            catch (Exception e) { status = e.Message; plan = null; }
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status,MessageType.Info);
            if (plan != null) EditorGUILayout.TextArea(plan.Preview);
            EditorGUILayout.EndScrollView();
        }
    }
}
