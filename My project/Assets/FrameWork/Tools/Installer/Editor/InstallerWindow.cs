#if UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public sealed class InstallerWindow : EditorWindow
    {
        [Flags]
        enum Modules { Core=1, Gameplay=2, Foundation=4, Base=8, Features=16, Integrations=32 }
        Modules modules = Modules.Foundation;
        bool full = true, embedded, update, fallback, backends, busy;
        string target = "", report = "";
        Vector2 scroll;

        [MenuItem("Tools/FrameWork/Installer")]
        static void Open() => GetWindow<InstallerWindow>("FrameWork Installer");

        void OnGUI()
        {
            var script = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Import-FrameWork.ps1"));
            if (!File.Exists(script) || !string.Equals(Path.GetFullPath(Path.Combine(script, "../My project/Assets")),
                Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase))
            {
                EditorGUILayout.HelpBox("Mở My project trong repo nguồn để chạy trình cài đặt.", MessageType.Info);
                return;
            }
            using (new EditorGUI.DisabledScope(busy))
            {
                if (GUILayout.Button("Chọn project đích đã đóng"))
                    target = EditorUtility.OpenFolderPanel("Project Unity", target, "");
                EditorGUILayout.SelectableLabel(target, GUILayout.Height(20));
                embedded = EditorGUILayout.Toggle("UPM embedded", embedded);
                full = EditorGUILayout.Toggle(embedded ? "Full (không test)" : "Full + tests", full);
                if (!full) modules = (Modules)EditorGUILayout.EnumFlagsField("Module", modules);
                EditorGUILayout.HelpBox("Cần PowerShell 7 trong PATH. Integrations cần Foundation và Features. Features cần Base. Base cần Core và Gameplay. Script tự thêm các phụ thuộc.", MessageType.Info);
                update = EditorGUILayout.Toggle("Cập nhật + sao lưu", update);
                fallback = EditorGUILayout.Toggle("Bỏ qua ZString", fallback);
                backends = EditorGUILayout.Toggle("UNITASK / PRIME_TWEEN", backends);
                using (new EditorGUI.DisabledScope(!Directory.Exists(target) || (!full && modules == 0)))
                {
                    if (GUILayout.Button("Xem trước")) Run(script, true);
                    if (GUILayout.Button("Áp dụng")) Run(script, false);
                }
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(report);
            EditorGUILayout.EndScrollView();
        }

        async void Run(string script, bool preview)
        {
            busy = true;
            report = "Đang kiểm tra…";
            var selection = full ? "Full" : (modules & (Modules)63).ToString().Replace(" ", "");
            var args = $"-NoProfile -NonInteractive -File \"{script}\" -ProjectPath \"{target}\" -Modules \"{selection}\""
                + (embedded ? " -EmbeddedPackage" : "") + (update ? " -Update" : "") + (fallback ? " -WithoutZString" : "")
                + (backends ? " -EnableBackends" : "") + (preview ? " -WhatIf" : "");
            try
            {
                report = await Task.Run(() =>
                {
                    using var process = Process.Start(new ProcessStartInfo("pwsh.exe", args)
                    {
                        UseShellExecute = false, CreateNoWindow = true,
                        RedirectStandardOutput = true, RedirectStandardError = true
                    });
                    var error = process.StandardError.ReadToEndAsync();
                    var output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    return $"Exit {process.ExitCode}\n{output}\n{error.Result}";
                });
            }
            catch (Exception e) { report = e.Message; }
            finally { busy = false; if (this) Repaint(); }
        }
    }
}
#endif
