using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Khai báo đường dẫn node lá; hệ thống tự thêm node cha. Asset này không lưu số đếm.</summary>
    [CreateAssetMenu(menuName = "FrameWork/Badges/Badge Catalog", fileName = "BadgeCatalog")]
    [MovedFrom("FrameWork.Badges")]
    public sealed class BadgeCatalog : ScriptableObject
    {
        public const string ResourcePath = "BadgeCatalog";

        [SerializeField, Tooltip("Đường dẫn phân cách bằng /. Ví dụ Task/Daily tự tạo node cha Task. Dùng chữ ASCII, số hoặc _; mỗi đoạn không bắt đầu bằng số.")]
        private List<string> paths = new List<string>
        {
            "Task/Daily", "Task/Weekly", "Shop/FreeGift", "Mail", "OnlineReward"
        };

        public IReadOnlyList<string> Paths => paths.AsReadOnly();

        public BadgeService CreateService() => new BadgeService(paths);

        /// <summary>Kiểm tra đường dẫn, bổ sung key cha và sắp xếp theo thứ tự ordinal.</summary>
        public static string[] GetAllKeys(IEnumerable<string> paths)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));
            var explicitPaths = new HashSet<string>(StringComparer.Ordinal);
            var keys = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                ValidatePath(path);
                if (!explicitPaths.Add(path)) throw new ArgumentException("Duplicate badge path: " + path, nameof(paths));
                string key = path;
                while (true)
                {
                    keys.Add(key);
                    int separator = key.LastIndexOf('/');
                    if (separator < 0) break;
                    key = key.Substring(0, separator);
                }
            }
            var result = new string[keys.Count];
            keys.CopyTo(result);
            return result;
        }

        private static void ValidatePath(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("Badge paths must not be empty.", nameof(path));
            bool segmentStart = true;
            foreach (char c in path)
            {
                if (c == '/')
                {
                    if (segmentStart) throw new ArgumentException("Empty badge path segment: " + path, nameof(path));
                    segmentStart = true;
                    continue;
                }
                bool letter = c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c == '_';
                bool digit = c >= '0' && c <= '9';
                if (!letter && (segmentStart || !digit))
                    throw new ArgumentException("Badge segments must be ASCII identifiers: " + path, nameof(path));
                segmentStart = false;
            }
            if (segmentStart) throw new ArgumentException("Badge paths must not end with '/': " + path, nameof(path));
        }
    }
}
