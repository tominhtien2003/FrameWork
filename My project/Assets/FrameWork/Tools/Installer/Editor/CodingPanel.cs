using System;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    internal sealed partial class CodingPanel
    {
        Hub.CodingConfig profile;
        Vector2 scroll;
        string status;
        bool preview, invalidProfile;

        public void Draw()
        {
            if (profile == null)
            {
                try { profile = Hub.CodingConfig.Load(); }
                catch (Exception ex) { invalidProfile = true; status = ex.Message; profile = new Hub.CodingConfig(); }
            }
            var p = profile;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            int choice = EditorGUILayout.Popup("Preset", Array.IndexOf(Hub.Presets,p.preset), Hub.Presets);
            if (Hub.Presets[choice] != p.preset) Hub.SelectPreset(p,Hub.Presets[choice]);
            EditorGUILayout.HelpBox(Hub.PresetGuide(p.preset),MessageType.Info);
            p.prefix = EditorGUILayout.TextField("Class prefix",p.prefix);
            p.useNamespace = EditorGUILayout.Toggle("Use namespace",p.useNamespace);
            if (p.useNamespace) p.rootNamespace = EditorGUILayout.TextField("Namespace",p.rootNamespace);
            p.regions = EditorGUILayout.Toggle("Regions",p.regions);
            p.privateUnderscore = EditorGUILayout.Toggle("Private _camelCase",p.privateUnderscore);
            p.serializedUnderscore = EditorGUILayout.Toggle("Serialized _camelCase",p.serializedUnderscore);
            p.vietnameseComments = EditorGUILayout.Toggle("Comment tiếng Việt",p.vietnameseComments);
            p.vietnameseTooltips = EditorGUILayout.Toggle("Tooltip tiếng Việt",p.vietnameseTooltips);
            EditorGUILayout.LabelField("Quy tắc áp dụng", EditorStyles.boldLabel);
            p.reuse = EditorGUILayout.Toggle("Reuse first",p.reuse);
            p.performance = EditorGUILayout.Toggle("Performance",p.performance);
            p.pool = EditorGUILayout.Toggle("Pool lifecycle",p.pool);
            p.asyncSafety = EditorGUILayout.Toggle("Async",p.asyncSafety);
            p.data = EditorGUILayout.Toggle("Data",p.data);
            p.tests = EditorGUILayout.Toggle("Tests",p.tests);
            p.workflow = EditorGUILayout.Toggle("AI workflow",p.workflow);
            EditorGUILayout.LabelField("Quy tắc riêng");
            p.custom = EditorGUILayout.TextArea(p.custom,GUILayout.MinHeight(70));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Import")) Try(() =>
                {
                    var path = EditorUtility.OpenFilePanel("Import", "", "json");
                    if (path.Length > 0)
                    {
                        profile = Hub.CodingConfig.Parse(System.IO.File.ReadAllText(path));
                        invalidProfile = false;
                    }
                });
                if (GUILayout.Button("Export")) Try(() =>
                {
                    var path = EditorUtility.SaveFilePanel("Export","","CodingRules","json");
                    if (path.Length > 0) p.Save(path);
                });
                if (GUILayout.Button("Validate")) Try(p.Validate);
                using (new EditorGUI.DisabledScope(invalidProfile))
                    if (GUILayout.Button("Apply")) Try(() => p.Save());
            }
            if (invalidProfile) EditorGUILayout.HelpBox("Cấu hình lỗi. Import JSON hợp lệ trước khi Apply.", MessageType.Error);
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            preview = EditorGUILayout.Foldout(preview,"Preview JSON");
            if (preview) EditorGUILayout.TextArea(JsonUtility.ToJson(p,true));
            if (GUILayout.Button("AI Documentation (cấu hình đã lưu)")) Try(Hub.Publish);
            Templates(p);
            Extras(p);
            EditorGUILayout.EndScrollView();
        }

        string scriptName = "Enemy";
        Hub.ScriptKind kind;
        void Templates(Hub.CodingConfig p)
        {
            EditorGUILayout.LabelField("Script Template • Assets/0_Game/Scripts", EditorStyles.boldLabel);
            kind = (Hub.ScriptKind)EditorGUILayout.EnumPopup("Template", kind);
            scriptName = EditorGUILayout.TextField("Name",scriptName);
            if (GUILayout.Button("Preview / Create")) Try(() =>
            {
                var source = Hub.Template(p,scriptName,kind,out var file);
                if (EditorUtility.DisplayDialog(file,source,"Create","Cancel")) Hub.CreateScript(p,scriptName,kind);
            });
        }

        partial void Extras(Hub.CodingConfig p);

        void Try(Action action)
        {
            try { action(); status = "OK"; }
            catch (Exception error) { status = error.Message; }
        }
    }
}
