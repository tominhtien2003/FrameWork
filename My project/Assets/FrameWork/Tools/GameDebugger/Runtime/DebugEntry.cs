using System;
using UnityEngine;

namespace FrameWork
{
    public enum DebugArgumentKind { None, Integer, Float, Boolean, Text }

    /// <summary>Lệnh đã đăng ký; không thể chạy sau khi bị thay thế hoặc hủy đăng ký.</summary>
    public sealed class DebugCommand
    {
        public UnityEngine.Object Owner { get; internal set; }
        public string Id { get; internal set; }
        public string Group { get; internal set; }
        public string Label { get; internal set; }
        public string Description { get; internal set; }
        public DebugArgumentKind ArgumentKind { get; internal set; }
        public string DefaultInput { get; internal set; }
        public bool RequiresConfirmation { get; internal set; }
        internal Func<bool> Available;
        internal Action Action;
        internal Action<int> IntegerAction;
        internal Action<float> FloatAction;
        internal Action<bool> BooleanAction;
        internal Action<string> TextAction;
        internal double Min;
        internal double Max;
    }

    /// <summary>Giá trị theo dõi được lưu đệm; đọc trên luồng chính tối đa bốn lần mỗi giây.</summary>
    public sealed class DebugWatch
    {
        public UnityEngine.Object Owner { get; internal set; }
        public string Id { get; internal set; }
        public string Group { get; internal set; }
        public string Label { get; internal set; }
        public string Description { get; internal set; }
        public string Value { get; internal set; } = "—";
        public string Error { get; internal set; }
        internal Func<string> Read;
    }

    public readonly struct DebugLogEntry
    {
        public string Time { get; }
        public string Label { get; }
        public bool Success { get; }
        public string Message { get; }
        public string CommandId { get; }
        public string OwnerName { get; }
        public string Input { get; }
        public string StackTrace { get; }

        internal DebugLogEntry(DebugCommand command, string input, bool success, string message, string stackTrace)
        {
            Time = DateTime.Now.ToString("HH:mm:ss");
            Label = command != null ? command.Group + "/" + command.Label : "Không xác định";
            CommandId = command?.Id ?? "";
            OwnerName = command != null && command.Owner != null ? command.Owner.name : "Không có đối tượng";
            Input = input ?? "";
            StackTrace = stackTrace ?? "";
            Success = success;
            Message = message;
        }
    }
}
