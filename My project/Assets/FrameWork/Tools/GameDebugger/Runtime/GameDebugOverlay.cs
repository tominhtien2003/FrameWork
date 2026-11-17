using System.Diagnostics;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
#endif

namespace FrameWork
{
    /// <summary>
    /// Giao diện IMGUI tùy chọn cho Editor và bản phát triển; cần thêm vào scene.
    /// Khóa UI của game và các script nhận input được gán trong Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10000)]
    [AddComponentMenu("FrameWork/Tools/Game Debug Overlay")]
    public sealed class GameDebugOverlay : MonoBehaviour
    {
        [SerializeField, InspectorName("Mở khi bật component")] private bool openOnEnable;
        [SerializeField, InspectorName("Tỉ lệ giao diện"), Range(0.75f, 2.5f)] private float interfaceScale = 1.25f;
        [Tooltip("Tạm tắt các script nhận input khi mở bảng debug. Tự khôi phục trạng thái khi đóng.")]
        [SerializeField, InspectorName("Script nhận input cần khóa")] private Behaviour[] gameplayInputTargets;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool visible;
        private readonly GameDebugInputBlocker inputBlocker = new GameDebugInputBlocker();
        private int revision = -1;
        private int tab;
        private string search = string.Empty;
        private string status = "Sẵn sàng";
        private Vector2 scroll;
        private readonly List<DebugCommand> commands = new List<DebugCommand>();
        private readonly List<DebugWatch> watches = new List<DebugWatch>();
        private readonly Dictionary<DebugCommand, string> inputs = new Dictionary<DebugCommand, string>();
        private readonly List<DebugCommand> staleInputs = new List<DebugCommand>();
        private DebugCommand pendingCommand;
        private string pendingInput;
        private bool pendingConfirmed;
        private DebugCommand confirmationCommand;
        private string confirmationInput;
        private GUIStyle wrappedLabel;
        private static readonly string[] Tabs = { "Commands", "Watches", "History" };

        public bool IsVisible => visible && isActiveAndEnabled;

        private void OnEnable()
        {
            visible = openOnEnable;
            revision = -1;
            if (visible) inputBlocker.Apply(gameplayInputTargets);
        }

        private void OnDisable()
        {
            visible = false;
            inputBlocker.Release();
            pendingCommand = null;
            confirmationCommand = null;
            commands.Clear();
            watches.Clear();
            inputs.Clear();
            revision = -1;
        }

        private void Update()
        {
            if (visible) inputBlocker.Apply(gameplayInputTargets);
            else inputBlocker.Release();
            // Chạy ngoài IMGUI vì lệnh có thể đóng scene hoặc thay đổi bộ đăng ký.
            if (pendingCommand != null)
            {
                DebugCommand command = pendingCommand;
                string input = pendingInput;
                bool confirmed = pendingConfirmed;
                pendingCommand = null;
                bool success = GameDebug.TryExecute(command, input, out string message, confirmed);
                if (this == null) return;
                status = (success ? "Thành công: " : "Thất bại: ") + message;
            }

            if (!visible) return;
            GameDebug.Poll();
            RefreshSnapshot();
        }

        private void RefreshSnapshot()
        {
            if (revision == GameDebug.Revision) return;
            revision = GameDebug.Revision;
            commands.Clear();
            watches.Clear();
            foreach (DebugCommand command in GameDebug.Commands) commands.Add(command);
            foreach (DebugWatch watch in GameDebug.Watches) watches.Add(watch);
            commands.Sort((a, b) => CompareEntries(a.Group, a.Label, b.Group, b.Label));
            watches.Sort((a, b) => CompareEntries(a.Group, a.Label, b.Group, b.Label));

            staleInputs.Clear();
            foreach (var entry in inputs)
                if (!commands.Contains(entry.Key)) staleInputs.Add(entry.Key);
            foreach (DebugCommand stale in staleInputs) inputs.Remove(stale);
        }

        private static int CompareEntries(string firstGroup, string firstLabel, string secondGroup, string secondLabel)
        {
            int group = string.Compare(firstGroup, secondGroup, StringComparison.OrdinalIgnoreCase);
            return group != 0 ? group : string.Compare(firstLabel, secondLabel, StringComparison.OrdinalIgnoreCase);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !GameDebug.Enabled) return;
            Matrix4x4 previousMatrix = GUI.matrix;
            bool previousEnabled = GUI.enabled;
            try
            {
                float scale = Mathf.Clamp(interfaceScale, 0.75f, 2.5f);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
                Rect safe = Screen.safeArea;
                Rect area = new Rect(safe.x / scale + 8f, (Screen.height - safe.yMax) / scale + 8f,
                    Mathf.Max(1f, safe.width / scale - 16f), Mathf.Max(1f, safe.height / scale - 16f));
                if (!visible)
                {
                    if (GUI.Button(new Rect(area.x, area.y, Mathf.Min(130f, area.width), 36f), "Game Debugger")) Show();
                    return;
                }

                if (wrappedLabel == null) wrappedLabel = new GUIStyle(GUI.skin.label) { wordWrap = true };
                area.width = Mathf.Min(720f, area.width);
                area.height = Mathf.Min(720f, area.height);
                GUILayout.BeginArea(area, GUI.skin.window);
                try
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("BẢNG DEBUG · BẢN PHÁT TRIỂN");
                    if (GUILayout.Button("Close", GUILayout.Width(60f))) Hide();
                    GUILayout.EndHorizontal();
                    tab = GUILayout.Toolbar(tab, Tabs);
                    GUILayout.BeginHorizontal();
                    DrawQuickButton("Pause", "time.pause");
                    DrawQuickButton("×0.25", "time.slow");
                    DrawQuickButton("×1", "time.normal");
                    DrawQuickButton("×2", "time.fast");
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Tìm kiếm", GUILayout.Width(48f));
                    search = GUILayout.TextField(search);
                    GUILayout.EndHorizontal();

                    if (confirmationCommand != null) DrawConfirmation();

                    scroll = GUILayout.BeginScrollView(scroll);
                    try
                    {
                        if (tab == 0) DrawCommands();
                        else if (tab == 1) DrawWatches();
                        else DrawHistory();
                    }
                    finally { GUILayout.EndScrollView(); }
                    GUILayout.Label(status, wrappedLabel);
                }
                finally { GUILayout.EndArea(); }
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.enabled = previousEnabled;
            }
        }

        private void DrawCommands()
        {
            if (commands.Count == 0) GUILayout.Label("Chưa có lệnh. Thêm GameDebugProvider vào đối tượng đang hoạt động trong scene.", wrappedLabel);
            string lastGroup = null;
            foreach (DebugCommand command in commands)
            {
                if (!Matches(command.Group, command.Label, command.Id)) continue;
                if (lastGroup != command.Group)
                {
                    GUILayout.Space(6f);
                    GUILayout.Label(command.Group, GUI.skin.box);
                    lastGroup = command.Group;
                }
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(command.Label + "  [" + OwnerName(command.Owner) + "]", wrappedLabel);
                if (!string.IsNullOrEmpty(command.Description)) GUILayout.Label(command.Description, wrappedLabel);
                if (!inputs.TryGetValue(command, out string input)) input = command.DefaultInput;
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && pendingCommand == null && confirmationCommand == null;
                if (command.ArgumentKind == DebugArgumentKind.Boolean)
                {
                    bool.TryParse(input, out bool value);
                    input = GUILayout.Toggle(value, "Enabled").ToString();
                }
                else if (command.ArgumentKind != DebugArgumentKind.None)
                {
                    GUILayout.Label(command.ArgumentKind == DebugArgumentKind.Integer ? "Giá trị (số nguyên)" :
                        command.ArgumentKind == DebugArgumentKind.Float ? "Giá trị (số thực)" : "Giá trị (văn bản)");
                    input = GUILayout.TextField(input ?? string.Empty);
                }
                inputs[command] = input;
                bool canExecute = GameDebug.CanExecute(command, out string reason);
                GUI.enabled = GUI.enabled && canExecute;
                if (GUILayout.Button("Run", GUILayout.MinHeight(30f)))
                {
                    if (command.RequiresConfirmation)
                    {
                        confirmationCommand = command;
                        confirmationInput = input;
                    }
                    else Queue(command, input, false);
                }
                GUI.enabled = previousEnabled;
                if (!canExecute) GUILayout.Label(reason, wrappedLabel);
                GUILayout.EndVertical();
            }
        }

        private void DrawWatches()
        {
            if (watches.Count == 0) GUILayout.Label("Chưa có giá trị theo dõi.", wrappedLabel);
            foreach (DebugWatch watch in watches)
            {
                if (!Matches(watch.Group, watch.Label, watch.Id)) continue;
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(watch.Group + " / " + watch.Label + "  [" + OwnerName(watch.Owner) + "]", wrappedLabel);
                GUILayout.Label(string.IsNullOrEmpty(watch.Error) ? watch.Value : "Lỗi: " + watch.Error, wrappedLabel);
                if (!string.IsNullOrEmpty(watch.Description)) GUILayout.Label(watch.Description, wrappedLabel);
                GUILayout.EndVertical();
            }
        }

        private void DrawHistory()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy History")) GUIUtility.systemCopyBuffer = GameDebug.ExportHistory();
            if (GUILayout.Button("Clear History")) GameDebug.ClearHistory();
            GUILayout.EndHorizontal();
            var history = GameDebug.History;
            if (history.Count == 0) GUILayout.Label("Phiên này chưa chạy lệnh nào.", wrappedLabel);
            for (int i = history.Count - 1; i >= 0; i--)
            {
                var entry = history[i];
                if (!Matches(entry.Label, entry.Message, entry.OwnerName) &&
                    !Matches(entry.CommandId, entry.Input, entry.StackTrace)) continue;
                GUILayout.Label(entry.Time + " · " + (entry.Success ? "THÀNH CÔNG" : "THẤT BẠI") + " · " + entry.Label, wrappedLabel);
                GUILayout.Label(entry.Message, wrappedLabel);
                GUILayout.Label($"Đối tượng: {entry.OwnerName} | ID: {entry.CommandId}\nĐầu vào: {entry.Input}", wrappedLabel);
                if (!string.IsNullOrEmpty(entry.StackTrace)) GUILayout.Label(entry.StackTrace, wrappedLabel);
                GUILayout.Space(6f);
            }
        }

        private void DrawConfirmation()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Chạy \"" + confirmationCommand.Label + "\"?", wrappedLabel);
            if (confirmationCommand.ArgumentKind != DebugArgumentKind.None)
                GUILayout.Label("Giá trị: " + confirmationInput, wrappedLabel);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Confirm"))
            {
                Queue(confirmationCommand, confirmationInput, true);
                confirmationCommand = null;
            }
            if (GUILayout.Button("Cancel")) confirmationCommand = null;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void Queue(DebugCommand command, string input, bool confirmed)
        {
            pendingCommand = command;
            pendingInput = input;
            pendingConfirmed = confirmed;
        }

        private void DrawQuickButton(string label, string id)
        {
            DebugCommand found = null;
            foreach (var command in commands)
                if (command.Owner is GameDebugBuiltins && command.Id == id) { found = command; break; }
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && found != null && pendingCommand == null && confirmationCommand == null && GameDebug.CanExecute(found, out _);
            if (GUILayout.Button(label)) Queue(found, found.DefaultInput, false);
            GUI.enabled = wasEnabled;
        }

        private bool Matches(string first, string second, string third) => string.IsNullOrEmpty(search) ||
            Contains(first, search) || Contains(second, search) || Contains(third, search);
        private static bool Contains(string text, string value) =>
            !string.IsNullOrEmpty(text) && text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        private static string OwnerName(UnityEngine.Object owner) => owner != null ? owner.name : "Đối tượng không còn tồn tại";
#else
        public bool IsVisible => false;
#endif

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Show()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!isActiveAndEnabled) return;
            visible = true;
            inputBlocker.Apply(gameplayInputTargets);
            revision = -1;
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Hide()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            visible = false;
            inputBlocker.Release();
            confirmationCommand = null;
            pendingCommand = null;
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Toggle()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (visible) Hide(); else Show();
#endif
        }
    }
}
