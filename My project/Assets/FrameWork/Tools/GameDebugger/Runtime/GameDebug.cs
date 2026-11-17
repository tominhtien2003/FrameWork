using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork
{
    /// <summary>Bộ đăng ký debug chỉ dùng trên luồng chính. Bản phát hành loại bỏ lời gọi đăng ký và tham số.</summary>
    public static class GameDebug
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool Enabled => true;
#else
        public static bool Enabled => false;
#endif
        private static readonly List<DebugCommand> commands = new List<DebugCommand>();
        private static readonly List<DebugWatch> watches = new List<DebugWatch>();
        private static readonly List<DebugLogEntry> history = new List<DebugLogEntry>(100);
        private static readonly List<DebugWatch> watchSnapshot = new List<DebugWatch>();
        public static IReadOnlyList<DebugCommand> Commands { get; } = commands.AsReadOnly();
        public static IReadOnlyList<DebugWatch> Watches { get; } = watches.AsReadOnly();
        public static IReadOnlyList<DebugLogEntry> History { get; } = history.AsReadOnly();
        public static int Revision { get; private set; }
        /// <summary>Kiểm tra cờ này trước khi đọc input trong hệ thống điều khiển tự viết.</summary>
        public static bool IsInputBlocked => GameDebugInputBlocker.IsBlocked;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void ClearHistory() => history.Clear();

        public static string ExportHistory()
        {
            var text = new System.Text.StringBuilder();
            foreach (var entry in history)
            {
                text.AppendLine($"{entry.Time} | {(entry.Success ? "THÀNH CÔNG" : "THẤT BẠI")} | {entry.Label} | ID: {entry.CommandId}");
                text.AppendLine($"Đối tượng: {entry.OwnerName} | Đầu vào: {entry.Input}");
                text.AppendLine(entry.Message);
                if (!string.IsNullOrEmpty(entry.StackTrace)) text.AppendLine(entry.StackTrace);
            }
            return text.ToString();
        }
        private static double lastPoll = double.NegativeInfinity;
        private static bool polling;
        private static bool executing;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Command(Object owner, string id, string group, string label, Action action,
            Func<bool> canExecute = null, bool requiresConfirmation = false, string description = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (action == null) throw new ArgumentNullException(nameof(action));
            var entry = Create(owner, id, group, label, DebugArgumentKind.None, "", canExecute, requiresConfirmation, description);
            entry.Action = action;
            Put(entry);
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void CommandInt(Object owner, string id, string group, string label, Action<int> action,
            int defaultValue = 0, int min = int.MinValue, int max = int.MaxValue,
            Func<bool> canExecute = null, bool requiresConfirmation = false, string description = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (min > max || defaultValue < min || defaultValue > max) throw new ArgumentException("Khoảng số nguyên hoặc giá trị mặc định không hợp lệ.");
            var entry = Create(owner, id, group, label, DebugArgumentKind.Integer, defaultValue.ToString(CultureInfo.InvariantCulture), canExecute, requiresConfirmation, description);
            entry.IntegerAction = action; entry.Min = min; entry.Max = max;
            Put(entry);
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void CommandFloat(Object owner, string id, string group, string label, Action<float> action,
            float defaultValue = 0f, float min = -float.MaxValue, float max = float.MaxValue,
            Func<bool> canExecute = null, bool requiresConfirmation = false, string description = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (!Finite(defaultValue) || !Finite(min) || !Finite(max) || min > max || defaultValue < min || defaultValue > max)
                throw new ArgumentException("Khoảng số thực hoặc giá trị mặc định không hợp lệ.");
            var entry = Create(owner, id, group, label, DebugArgumentKind.Float, defaultValue.ToString("R", CultureInfo.InvariantCulture), canExecute, requiresConfirmation, description);
            entry.FloatAction = action; entry.Min = min; entry.Max = max;
            Put(entry);
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void CommandBool(Object owner, string id, string group, string label, Action<bool> action,
            bool defaultValue = false, Func<bool> canExecute = null, bool requiresConfirmation = false, string description = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (action == null) throw new ArgumentNullException(nameof(action));
            var entry = Create(owner, id, group, label, DebugArgumentKind.Boolean, defaultValue.ToString(), canExecute, requiresConfirmation, description);
            entry.BooleanAction = action;
            Put(entry);
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void CommandText(Object owner, string id, string group, string label, Action<string> action,
            string defaultValue = "", Func<bool> canExecute = null, bool requiresConfirmation = false, string description = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (defaultValue != null && defaultValue.Length > 4096) throw new ArgumentException("Văn bản giới hạn 4096 ký tự.");
            var entry = Create(owner, id, group, label, DebugArgumentKind.Text, defaultValue ?? "", canExecute, requiresConfirmation, description);
            entry.TextAction = action;
            Put(entry);
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Watch(Object owner, string id, string group, string label, Func<string> read, string description = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Validate(owner, id, label);
            if (read == null) throw new ArgumentNullException(nameof(read));
            var entry = new DebugWatch { Owner = owner, Id = id, Group = NormalizeGroup(group), Label = label, Read = read, Description = description ?? "" };
            for (int i = 0; i < watches.Count; i++)
                if (ReferenceEquals(watches[i].Owner, owner) && watches[i].Id == id)
                { watches[i] = entry; Revision++; return; }
            watches.Add(entry); Revision++;
#endif
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Unregister(Object owner)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool changed = false;
            for (int i = commands.Count - 1; i >= 0; i--)
                if (ReferenceEquals(commands[i].Owner, owner)) { commands.RemoveAt(i); changed = true; }
            for (int i = watches.Count - 1; i >= 0; i--)
                if (ReferenceEquals(watches[i].Owner, owner)) { watches.RemoveAt(i); changed = true; }
            if (changed) Revision++;
#endif
        }

        public static bool CanExecute(DebugCommand command, out string reason)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!Application.isPlaying) { reason = "Vào Play Mode để chạy lệnh."; return false; }
            if (command == null || !commands.Contains(command)) { reason = "Lệnh không còn được đăng ký."; return false; }
            if (!OwnerAvailable(command.Owner)) { reason = "Đối tượng đã bị hủy, ngừng hoạt động hoặc bị tắt."; return false; }
            try
            {
                if (command.Available != null && !command.Available()) { reason = "Không thể chạy lệnh trong trạng thái game hiện tại."; return false; }
            }
            catch (Exception e) { reason = "Kiểm tra điều kiện chạy thất bại: " + e.Message; return false; }
            // Hàm gọi lại có thể hủy đăng ký, thay lệnh hoặc hủy đối tượng sở hữu.
            if (!commands.Contains(command) || !OwnerAvailable(command.Owner)) { reason = "Lệnh đã thay đổi trong lúc kiểm tra điều kiện."; return false; }
            reason = ""; return true;
#else
            reason = "Bảng debug bị tắt trong bản phát hành."; return false;
#endif
        }

        public static bool TryExecute(DebugCommand command, string input, out string message, bool confirmed = false)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (executing) { message = "Không hỗ trợ chạy lệnh lồng nhau."; return false; }
            executing = true;
            bool success = false;
            string stackTrace = "";
            message = "";
            try
            {
                if (!CanExecute(command, out message)) return false;
                if (command.RequiresConfirmation && !confirmed) { message = "Cần xác nhận."; return false; }
                input = input ?? "";
                switch (command.ArgumentKind)
                {
                    case DebugArgumentKind.None: command.Action(); break;
                    case DebugArgumentKind.Integer:
                        if (!int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer) || integer < command.Min || integer > command.Max)
                        { message = "Nhập số nguyên trong khoảng " + command.Min + " đến " + command.Max + "."; return false; }
                        command.IntegerAction(integer); break;
                    case DebugArgumentKind.Float:
                        if (!float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) || !Finite(number) || number < command.Min || number > command.Max)
                        { message = "Nhập số hữu hạn trong khoảng " + command.Min + " đến " + command.Max + " (dấu thập phân: .)."; return false; }
                        command.FloatAction(number); break;
                    case DebugArgumentKind.Boolean:
                        if (!bool.TryParse(input, out bool flag)) { message = "Nhập true hoặc false."; return false; }
                        command.BooleanAction(flag); break;
                    case DebugArgumentKind.Text:
                        if (input.Length > 4096) { message = "Văn bản giới hạn 4096 ký tự."; return false; }
                        command.TextAction(input); break;
                    default: message = "Kiểu tham số chưa được hỗ trợ."; return false;
                }
                success = true; message = "Hoàn tất."; return true;
            }
            catch (Exception e) { stackTrace = e.ToString(); message = e.GetType().Name + ": " + e.Message; return false; }
            finally
            {
                executing = false;
                Record(command, input, success, message, stackTrace);
            }
#else
            message = "Bảng debug bị tắt trong bản phát hành."; return false;
#endif
        }

        /// <summary>Gọi từ bảng debug đang mở. Không đọc giá trị nếu không có giao diện gọi Poll.</summary>
        public static void Poll()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (polling || !Application.isPlaying) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now >= lastPoll && now - lastPoll < 0.25) return;
            lastPoll = now; polling = true;
            try
            {
                bool changed = false;
                for (int i = commands.Count - 1; i >= 0; i--)
                    if (commands[i].Owner == null) { commands.RemoveAt(i); changed = true; }
                for (int i = watches.Count - 1; i >= 0; i--)
                    if (watches[i].Owner == null) { watches.RemoveAt(i); changed = true; }
                if (changed) Revision++;
                watchSnapshot.Clear(); watchSnapshot.AddRange(watches);
                for (int i = 0; i < watchSnapshot.Count; i++)
                {
                    var watch = watchSnapshot[i];
                    if (!watches.Contains(watch)) continue;
                    if (!OwnerAvailable(watch.Owner)) { watch.Error = "Đối tượng ngừng hoạt động hoặc bị tắt."; continue; }
                    try { watch.Value = watch.Read() ?? "(null)"; watch.Error = null; }
                    catch (Exception e) { watch.Error = e.GetType().Name + ": " + e.Message; }
                }
            }
            finally { watchSnapshot.Clear(); polling = false; }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            commands.Clear(); watches.Clear(); history.Clear(); watchSnapshot.Clear();
            Revision++; lastPoll = double.NegativeInfinity; polling = false; executing = false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool OwnerAvailable(Object owner)
        {
            if (owner == null) return false;
            if (owner is Behaviour behaviour) return behaviour.isActiveAndEnabled;
            if (owner is Component component) return component.gameObject.activeInHierarchy;
            if (owner is GameObject gameObject) return gameObject.activeInHierarchy;
            return true;
        }
        private static string NormalizeGroup(string group) => string.IsNullOrWhiteSpace(group) ? "Chung" : group.Trim();
        private static void Validate(Object owner, string id, string label)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Cần ID ổn định cho lệnh hoặc giá trị theo dõi.", nameof(id));
            if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException("Cần tên hiển thị.", nameof(label));
        }
        private static DebugCommand Create(Object owner, string id, string group, string label, DebugArgumentKind kind,
            string defaultInput, Func<bool> available, bool confirmation, string description)
        {
            Validate(owner, id, label);
            return new DebugCommand { Owner = owner, Id = id, Group = NormalizeGroup(group), Label = label,
                ArgumentKind = kind, DefaultInput = defaultInput, Available = available,
                RequiresConfirmation = confirmation, Description = description ?? "" };
        }
        private static void Put(DebugCommand entry)
        {
            for (int i = 0; i < commands.Count; i++)
                if (ReferenceEquals(commands[i].Owner, entry.Owner) && commands[i].Id == entry.Id)
                { commands[i] = entry; Revision++; return; }
            commands.Add(entry); Revision++;
        }
        private static void Record(DebugCommand command, string input, bool success, string message, string stackTrace)
        {
            if (history.Count == 100) history.RemoveAt(0);
            history.Add(new DebugLogEntry(command, input, success, message, stackTrace));
        }
#endif
    }
}
