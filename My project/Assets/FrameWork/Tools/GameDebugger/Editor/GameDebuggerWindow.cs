using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Debugging.Editor
{
    /// <summary>Cửa sổ Editor cho bộ đăng ký lệnh debug; không sở hữu đối tượng gameplay.</summary>
    public sealed class GameDebuggerWindow : EditorWindow
    {
        private const double RefreshInterval = 0.25;
        private static readonly string[] Tabs = { "Commands", "Watches", "History" };
        private static readonly GUIContent OwnerLabel = new GUIContent("Đối tượng", "Lọc theo đối tượng đăng ký hoặc GameObject tương ứng.");

        [SerializeField] private int selectedTab;
        [SerializeField] private string search = "";
        [SerializeField] private string selectedGroup = "";
        [SerializeField] private Object selectedOwner;

        private readonly List<DebugCommand> commands = new List<DebugCommand>();
        private readonly List<DebugWatch> watches = new List<DebugWatch>();
        private readonly List<DebugLogEntry> history = new List<DebugLogEntry>();
        private readonly Dictionary<DebugCommand, string> arguments = new Dictionary<DebugCommand, string>();
        private readonly List<string> groupNames = new List<string>();
        private string[] groupLabels = { "Tất cả nhóm" };
        private int observedRevision = -1;
        private double nextRefresh;
        private Vector2 scroll;
        private DebugCommand pendingCommand;
        private string pendingInput;
        private bool pendingExecution;
        private string lastResult;
        private bool lastResultSucceeded;

        [MenuItem("Tools/FrameWork/Game Debugger", priority = 220)]
        public static void Open()
        {
            var window = GetWindow<GameDebuggerWindow>("Game Debugger");
            window.minSize = new Vector2(430f, 350f);
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(430f, 350f);
            observedRevision = -1;
            nextRefresh = 0;
            EditorApplication.update += Refresh;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += CancelPendingExecution;
        }

        private void OnDisable()
        {
            CancelPendingExecution();
            EditorApplication.update -= Refresh;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= CancelPendingExecution;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            CancelPendingExecution();
            observedRevision = -1;
            arguments.Clear();
            nextRefresh = 0;
            Repaint();
        }

        private void CancelPendingExecution()
        {
            EditorApplication.delayCall -= ExecutePending;
            pendingCommand = null;
            pendingInput = null;
            pendingExecution = false;
        }

        private void Refresh()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextRefresh) return;
            nextRefresh = now + RefreshInterval;

            if (Application.isPlaying) GameDebug.Poll();
            if (observedRevision != GameDebug.Revision) RebuildSnapshot();
            history.Clear();
            var currentHistory = GameDebug.History;
            for (int i = 0; i < currentHistory.Count; i++) history.Add(currentHistory[i]);
            Repaint();
        }

        private void RebuildSnapshot()
        {
            observedRevision = GameDebug.Revision;
            commands.Clear();
            watches.Clear();
            groupNames.Clear();

            var currentCommands = GameDebug.Commands;
            for (int i = 0; i < currentCommands.Count; i++)
            {
                DebugCommand command = currentCommands[i];
                commands.Add(command);
                AddGroup(command.Group);
                if (!arguments.ContainsKey(command)) arguments.Add(command, command.DefaultInput ?? "");
            }
            var currentWatches = GameDebug.Watches;
            for (int i = 0; i < currentWatches.Count; i++)
            {
                DebugWatch watch = currentWatches[i];
                watches.Add(watch);
                AddGroup(watch.Group);
            }
            // Bỏ dữ liệu nhập của lệnh đã đổi đăng ký hoặc đối tượng đã bị gỡ khỏi scene.
            var obsolete = new List<DebugCommand>();
            foreach (var item in arguments)
                if (!commands.Contains(item.Key)) obsolete.Add(item.Key);
            foreach (DebugCommand item in obsolete) arguments.Remove(item);

            commands.Sort((left, right) => CompareEntries(left.Group, left.Label, right.Group, right.Label));
            watches.Sort((left, right) => CompareEntries(left.Group, left.Label, right.Group, right.Label));
            groupNames.Sort(StringComparer.OrdinalIgnoreCase);
            groupLabels = new string[groupNames.Count + 1];
            groupLabels[0] = "Tất cả nhóm";
            for (int i = 0; i < groupNames.Count; i++) groupLabels[i + 1] = groupNames[i];
            if (!groupNames.Contains(selectedGroup)) selectedGroup = "";
        }

        private void AddGroup(string group)
        {
            if (!groupNames.Contains(group)) groupNames.Add(group);
        }

        private static int CompareEntries(string groupA, string labelA, string groupB, string labelB)
        {
            int result = StringComparer.OrdinalIgnoreCase.Compare(groupA, groupB);
            return result != 0 ? result : StringComparer.OrdinalIgnoreCase.Compare(labelA, labelB);
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Game Debugger", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(Application.isPlaying ? "ĐANG CHẠY" : "CHỈNH SỬA", EditorStyles.miniLabel);
            }

            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Vào Play Mode để chạy lệnh và đọc giá trị. Không chạy lệnh trong Edit Mode.", MessageType.Info);

            int tab = GUILayout.Toolbar(selectedTab, Tabs);
            DrawUtilities();
            if (tab != selectedTab) { selectedTab = tab; scroll = Vector2.zero; }

            using (new EditorGUILayout.HorizontalScope())
            {
                search = EditorGUILayout.TextField(new GUIContent("Tìm kiếm", "Tìm theo tên, ID, mô tả, nhóm hoặc tên đối tượng."), search);
                if (GUILayout.Button("Clear", GUILayout.Width(48))) search = "";
            }
            if (selectedTab != 2)
            {
                int groupIndex = string.IsNullOrEmpty(selectedGroup) ? 0 : groupNames.IndexOf(selectedGroup) + 1;
                int chosen = EditorGUILayout.Popup("Nhóm", Mathf.Max(0, groupIndex), groupLabels);
                selectedGroup = chosen == 0 ? "" : groupNames[chosen - 1];
                selectedOwner = EditorGUILayout.ObjectField(OwnerLabel, selectedOwner, typeof(Object), true);
            }

            if (!string.IsNullOrEmpty(lastResult))
                EditorGUILayout.HelpBox(lastResult, lastResultSucceeded ? MessageType.Info : MessageType.Warning);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (selectedTab == 0) DrawCommands();
            else if (selectedTab == 1) DrawWatches();
            else DrawHistory();
            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"{commands.Count} lệnh  ·  {watches.Count} giá trị theo dõi", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label("Cập nhật 4 Hz", EditorStyles.miniLabel);
            }
        }

        private void DrawCommands()
        {
            if (commands.Count == 0)
            {
                DrawSetupHelp();
                return;
            }
            int shown = 0;
            string lastGroup = null;
            foreach (DebugCommand command in commands)
            {
                if (!Matches(command.Owner, command.Id, command.Group, command.Label, command.Description)) continue;
                DrawGroup(command.Group, ref lastGroup);
                shown++;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    DrawEntryHeader(command.Label, command.Id, command.Owner);
                    if (!string.IsNullOrWhiteSpace(command.Description))
                        EditorGUILayout.LabelField(command.Description, EditorStyles.wordWrappedMiniLabel);

                    string input = arguments.TryGetValue(command, out string saved) ? saved : command.DefaultInput ?? "";
                    if (command.ArgumentKind != DebugArgumentKind.None)
                        input = DrawArgument(command.ArgumentKind, input);
                    arguments[command] = input;
                    bool canExecute = GameDebug.CanExecute(command, out string reason);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (command.RequiresConfirmation) GUILayout.Label("Cần xác nhận", EditorStyles.miniLabel);
                        GUILayout.FlexibleSpace();
                        using (new EditorGUI.DisabledScope(!Application.isPlaying || !canExecute || pendingExecution))
                        {
                            if (GUILayout.Button(command.RequiresConfirmation ? "Run…" : "Run", GUILayout.Width(82)))
                                QueueCommand(command, input);
                        }
                    }
                    if (!canExecute && Application.isPlaying && !string.IsNullOrEmpty(reason))
                        EditorGUILayout.LabelField(reason, EditorStyles.wordWrappedMiniLabel);
                }
            }
            if (shown == 0) EditorGUILayout.HelpBox("Không có lệnh phù hợp bộ lọc.", MessageType.Info);
        }

        private static string DrawArgument(DebugArgumentKind kind, string input)
        {
            if (kind == DebugArgumentKind.Boolean)
            {
                bool.TryParse(input, out bool value);
                return EditorGUILayout.Toggle("Value", value) ? "true" : "false";
            }
            string label = kind == DebugArgumentKind.Integer ? "Số nguyên" : kind == DebugArgumentKind.Float ? "Số thực" : "Văn bản";
            string result = EditorGUILayout.TextField(label, input);
            if (kind == DebugArgumentKind.Integer && !int.TryParse(result, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                EditorGUILayout.LabelField("Nhập số nguyên, ví dụ 100.", EditorStyles.miniLabel);
            if (kind == DebugArgumentKind.Float &&
                (!float.TryParse(result, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) || float.IsNaN(number) || float.IsInfinity(number)))
                EditorGUILayout.LabelField("Nhập số hữu hạn, dùng dấu '.' cho phần thập phân, ví dụ 0.25.", EditorStyles.miniLabel);
            return result;
        }

        private void DrawWatches()
        {
            if (watches.Count == 0)
            {
                EditorGUILayout.HelpBox("Chưa có giá trị theo dõi. Đăng ký bằng GameDebug.Watch trong GameDebugProvider.", MessageType.Info);
                return;
            }
            int shown = 0;
            string lastGroup = null;
            foreach (DebugWatch watch in watches)
            {
                if (!Matches(watch.Owner, watch.Id, watch.Group, watch.Label, watch.Description)) continue;
                DrawGroup(watch.Group, ref lastGroup);
                shown++;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    DrawEntryHeader(watch.Label, watch.Id, watch.Owner);
                    if (!string.IsNullOrWhiteSpace(watch.Description))
                        EditorGUILayout.LabelField(watch.Description, EditorStyles.wordWrappedMiniLabel);
                    if (!string.IsNullOrEmpty(watch.Error)) EditorGUILayout.HelpBox(watch.Error, MessageType.Warning);
                    else EditorGUILayout.SelectableLabel(watch.Value ?? "—", EditorStyles.wordWrappedLabel,
                        GUILayout.MinHeight(EditorGUIUtility.singleLineHeight), GUILayout.MaxHeight(72));
                }
            }
            if (shown == 0) EditorGUILayout.HelpBox("Không có giá trị phù hợp bộ lọc.", MessageType.Info);
        }

        private void DrawHistory()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Copy History")) EditorGUIUtility.systemCopyBuffer = GameDebug.ExportHistory();
                if (GUILayout.Button("Clear History")) { GameDebug.ClearHistory(); history.Clear(); }
            }
            EditorGUILayout.LabelField("Lần chạy mới nhất hiển thị trước. Lưu tối đa 100 lần chạy.", EditorStyles.wordWrappedMiniLabel);
            int shown = 0;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                DebugLogEntry item = history[i];
                if (!Contains(item.Label, search) && !Contains(item.Message, search) &&
                    !Contains(item.OwnerName, search) && !Contains(item.Input, search) &&
                    !Contains(item.CommandId, search) && !Contains(item.StackTrace, search)) continue;
                shown++;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField($"{item.Time}  {(item.Success ? "THÀNH CÔNG" : "THẤT BẠI")}  {item.Label}", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(item.Message ?? "", EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField($"Đối tượng: {item.OwnerName} | ID: {item.CommandId}", EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.LabelField("Đầu vào: " + item.Input, EditorStyles.wordWrappedLabel);
                    if (!string.IsNullOrEmpty(item.StackTrace))
                        EditorGUILayout.SelectableLabel(item.StackTrace, EditorStyles.wordWrappedMiniLabel, GUILayout.Height(90));
                }
            }
            if (shown == 0) EditorGUILayout.HelpBox("Không có lần chạy lệnh phù hợp tìm kiếm.", MessageType.Info);
        }

        private void QueueCommand(DebugCommand command, string input)
        {
            if (pendingExecution) return;
            pendingCommand = command;
            pendingInput = input;
            pendingExecution = true;
            EditorApplication.delayCall += ExecutePending;
        }

        private void DrawUtilities()
        {
            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(!Application.isPlaying || pendingExecution))
            {
                DrawQuickButton("Pause", "time.pause");
                DrawQuickButton("×0.25", "time.slow");
                DrawQuickButton("×1", "time.normal");
                DrawQuickButton("×2", "time.fast");
                DrawQuickButton("Restore", "time.restore");
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Refresh")) { observedRevision = -1; nextRefresh = 0; Refresh(); }
                if (GUILayout.Button("Reset Filters")) { search = ""; selectedGroup = ""; selectedOwner = null; }
                if (GUILayout.Button("Copy Session Info"))
                    EditorGUIUtility.systemCopyBuffer = $"Unity: {Application.unityVersion}\nNền tảng: {Application.platform}\nScene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}\nTốc độ thời gian: {Time.timeScale}";
            }
        }

        private void DrawQuickButton(string label, string id)
        {
            DebugCommand found = null;
            foreach (var command in commands)
                if (command.Owner is GameDebugBuiltins && command.Id == id) { found = command; break; }
            using (new EditorGUI.DisabledScope(found == null || !GameDebug.CanExecute(found, out _)))
                if (GUILayout.Button(label)) QueueCommand(found, found.DefaultInput);
        }

        private void ExecutePending()
        {
            DebugCommand command = pendingCommand;
            string input = pendingInput;
            CancelPendingExecution();
            if (this == null || command == null || !Application.isPlaying) return;
            if (command.RequiresConfirmation && !EditorUtility.DisplayDialog("Chạy lệnh debug?",
                    command.Label + "\n\n" + (command.Description ?? "Lệnh này thay đổi trạng thái game đang chạy.") +
                    (command.ArgumentKind == DebugArgumentKind.None ? "" : "\n\nGiá trị: " + input), "Run", "Cancel"))
                return;

            lastResultSucceeded = GameDebug.TryExecute(command, input, out string message, command.RequiresConfirmation);
            lastResult = command.Label + ": " + message;
            nextRefresh = 0;
            Refresh();
        }

        private bool Matches(Object owner, string id, string group, string label, string description)
        {
            if (!string.IsNullOrEmpty(selectedGroup) && !string.Equals(selectedGroup, group, StringComparison.Ordinal)) return false;
            if (selectedOwner != null && !OwnerMatches(owner, selectedOwner)) return false;
            return string.IsNullOrWhiteSpace(search) || Contains(id, search) || Contains(group, search) ||
                Contains(label, search) || Contains(description, search) || (owner != null && Contains(owner.name, search));
        }

        private static bool OwnerMatches(Object owner, Object filter)
        {
            if (owner == filter) return true;
            return filter is GameObject gameObject && owner is Component component && component.gameObject == gameObject;
        }

        private static bool Contains(string text, string term) =>
            string.IsNullOrWhiteSpace(term) || (!string.IsNullOrEmpty(text) && text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);

        private static void DrawEntryHeader(string label, string id, Object owner)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(new GUIContent(label, id), EditorStyles.boldLabel);
                using (new EditorGUI.DisabledScope(owner == null))
                {
                    if (GUILayout.Button(new GUIContent(owner != null ? owner.name : "Đối tượng không còn tồn tại", "Đánh dấu đối tượng trong Unity"),
                            EditorStyles.miniButton, GUILayout.MaxWidth(155)))
                        EditorGUIUtility.PingObject(owner);
                }
            }
        }

        private static void DrawGroup(string group, ref string previous)
        {
            if (string.Equals(previous, group, StringComparison.Ordinal)) return;
            GUILayout.Space(6);
            EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
            previous = group;
        }

        private static void DrawSetupHelp()
        {
            EditorGUILayout.HelpBox("Lệnh gameplay xuất hiện sau khi provider đăng ký trong Play Mode.\n\n" +
                "Tạo component kế thừa GameDebugProvider và ghi đè RegisterDebugCommands(). " +
                "Dùng GameDebug.Command, CommandInt, CommandFloat, CommandBool, CommandText hoặc Watch. " +
                "Gắn provider vào đối tượng scene quản lý hệ thống gameplay tương ứng.\n\n" +
                "Mỗi game cần tự kết nối hàm tiền tệ, máu và level của mình vào bảng debug.", MessageType.Info);
        }
    }
}
