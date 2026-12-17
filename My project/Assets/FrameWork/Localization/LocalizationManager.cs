using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Tra cứu bản dịch và đổi ngôn ngữ trên luồng chính của Unity.</summary>
    public static class LocalizationManager
    {
        private const string PreferenceKey = "FrameWork.Localization.Language";

        private static readonly List<LocalizedText> labels = new List<LocalizedText>();
        private static readonly List<LocalizedText> refreshQueue = new List<LocalizedText>();
        private static Dictionary<SystemLanguage, Dictionary<string, string>> translations;
        private static List<SystemLanguage> languages;
        private static Dictionary<string, string> fallback;
        private static Dictionary<string, string> active;
        private static SystemLanguage currentLanguage;
        private static bool notifying;
        private static readonly Dictionary<SystemLanguage, TMPro.TMP_FontAsset> fonts = new();
        public static TMPro.TMP_FontAsset CurrentFont
        {
            get { Warmup(); return fonts.TryGetValue(currentLanguage, out var font) ? font : null; }
        }

        public static event Action<SystemLanguage> LanguageChanged;

        public static SystemLanguage CurrentLanguage
        {
            get { Warmup(); return currentLanguage; }
        }

        public static int LanguageCount
        {
            get { Warmup(); return languages.Count; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            translations = null;
            languages = null;
            fallback = null;
            active = null;
            currentLanguage = SystemLanguage.Unknown;
            notifying = false;
            fonts.Clear();
            labels.Clear();
            refreshQueue.Clear();
            LanguageChanged = null;
        }

        /// <summary>Nạp bảng dịch và tạo cache. Có thể gọi trước khi mở UI.</summary>
        public static void Warmup()
        {
            if (translations != null) return;

            LocalizationTable table = Resources.Load<LocalizationTable>(LocalizationTable.ResourceName);
            int capacity = table != null ? table.languages.Length : 0;
            translations = new Dictionary<SystemLanguage, Dictionary<string, string>>(capacity);
            languages = new List<SystemLanguage>(capacity);
            if (table == null)
            {
                currentLanguage = SystemLanguage.Unknown;
                return;
            }

            foreach (LocalizationTable.Language column in table.languages)
            {
                if (column == null || column.language == SystemLanguage.Unknown ||
                    translations.ContainsKey(column.language)) continue;

                var entries = new Dictionary<string, string>(column.entries.Length, StringComparer.Ordinal);
                foreach (LocalizationTable.Entry entry in column.entries)
                {
                    if (!string.IsNullOrWhiteSpace(entry.key) && !string.IsNullOrWhiteSpace(entry.text))
                        entries.TryAdd(entry.key, entry.text);
                }

                translations.Add(column.language, entries);
                languages.Add(column.language);
                if (column.font != null) fonts[column.language] = column.font;
            }

            SystemLanguage defaultLanguage = table.defaultLanguage;
            if (!translations.TryGetValue(defaultLanguage, out fallback))
            {
                if (languages.Count == 0)
                {
                    currentLanguage = SystemLanguage.Unknown;
                    return;
                }

                defaultLanguage = languages[0];
                fallback = translations[defaultLanguage];
            }

            SystemLanguage preferred = table.useSystemLanguage ? Application.systemLanguage : defaultLanguage;
            var saved = (SystemLanguage)PlayerPrefs.GetInt(PreferenceKey, (int)preferred);
            currentLanguage = translations.TryGetValue(saved, out active) ? saved : defaultLanguage;
            active ??= fallback;
        }

        /// <summary>Lấy ngôn ngữ theo thứ tự trong bảng để dựng danh sách Settings.</summary>
        public static SystemLanguage GetLanguage(int index)
        {
            Warmup();
            return languages[index];
        }

        /// <summary>Đổi và lưu ngôn ngữ. Trả false nếu chưa hỗ trợ hoặc đang thông báo thay đổi.</summary>
        public static bool SetLanguage(SystemLanguage language)
        {
            Warmup();
            if (notifying || !translations.TryGetValue(language, out var entries)) return false;

            // Ghi cả khi người chơi chọn lại ngôn ngữ hiện tại để lưu lựa chọn tường minh.
            if (PlayerPrefs.GetInt(PreferenceKey, (int)SystemLanguage.Unknown) != (int)language)
            {
                PlayerPrefs.SetInt(PreferenceKey, (int)language);
                PlayerPrefs.Save();
            }

            bool changed = language != currentLanguage;
            currentLanguage = language;
            active = entries;

            notifying = true;
            try
            {
                // TMP có thể gọi callback khi đổi text. Bản sao giữ vòng lặp ổn định nếu UI bật/tắt trong callback.
                refreshQueue.AddRange(labels);
                for (int i = 0; i < refreshQueue.Count; i++)
                {
                    LocalizedText label = refreshQueue[i];
                    if (label == null || !label.isActiveAndEnabled) continue;
                    try { label.Refresh(); }
                    catch (Exception error) { Debug.LogException(error, label); }
                }
                if (changed && LanguageChanged != null)
                {
                    foreach (Action<SystemLanguage> listener in LanguageChanged.GetInvocationList())
                    {
                        try { listener(language); }
                        catch (Exception error) { Debug.LogException(error); }
                    }
                }
            }
            finally
            {
                refreshQueue.Clear();
                notifying = false;
            }
            return true;
        }

        /// <summary>Lấy bản dịch, rồi thử ngôn ngữ mặc định. Trả key khi thiếu cả hai.</summary>
        public static string Get(string key) => TryGet(key, out string text) ? text : key ?? string.Empty;

        public static string Format(string key, params object[] args) =>
            string.Format(System.Globalization.CultureInfo.CurrentCulture, Get(key), args);

        public static string Plural(string key, int count)
        {
            var language = CurrentLanguage;
            bool singular = language switch
            {
                SystemLanguage.Japanese or SystemLanguage.Chinese or SystemLanguage.Korean => false,
                SystemLanguage.French => count == 0 || count == 1,
                _ => count == 1 || count == -1
            };
            if (!TryGet(key + (singular ? ".one" : ".other"), out var format) &&
                !TryGet(key + ".other", out format)) format = Get(key);
            return string.Format(System.Globalization.CultureInfo.CurrentCulture, format, count);
        }

        public static bool TryGet(string key, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(key)) return false;

            Warmup();
            if (active != null && active.TryGetValue(key, out text)) return true;
            return fallback != null && fallback != active && fallback.TryGetValue(key, out text);
        }

        internal static void Bind(LocalizedText label)
        {
            labels.Add(label);
            // Mở rộng lúc bật UI để đổi ngôn ngữ không phải cấp phát mảng snapshot.
            if (refreshQueue.Capacity < labels.Capacity) refreshQueue.Capacity = labels.Capacity;
        }

        internal static void Unbind(LocalizedText label) => labels.Remove(label);
    }
}
