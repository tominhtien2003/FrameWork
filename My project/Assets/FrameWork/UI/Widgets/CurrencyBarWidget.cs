using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    /// <summary>
    /// Widget thanh tiền tệ tái sử dụng, định dạng số bằng char[] tái dùng để giảm cấp phát GC.
    /// Không gắn cứng một service ví cụ thể để dùng được cho mọi thể loại game.
    /// </summary>
    [AddComponentMenu("FrameWork/UI/Widgets/Currency Bar Widget")]
    public sealed class CurrencyBarWidget : MonoBehaviour
    {
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private Image iconImage;
        [SerializeField] private string currencyId = "coin";
        [SerializeField] private bool useCompactFormat = true;

        private readonly char[] _buffer = new char[24];
        private long _currentValue = long.MinValue;
        private Func<long> _reader;

        public string CurrencyId => currencyId;
        public long CurrentValue => _currentValue == long.MinValue ? 0 : _currentValue;

        public void Bind(Func<long> valueReader, Sprite icon = null)
        {
            _reader = valueReader;
            if (icon != null && iconImage != null) iconImage.sprite = icon;
            Refresh();
        }

        public void Unbind() => _reader = null;

        public void Refresh()
        {
            if (_reader != null) SetValue(_reader());
        }

        public void SetValue(long value)
        {
            if (_currentValue == value) return;
            _currentValue = value;
            if (valueText == null) return;

            int length = FormatNumber(value, _buffer, useCompactFormat);
            valueText.SetCharArray(_buffer, 0, length);
        }

        /// <summary>Định dạng số nguyên vào buffer không cấp phát string khi không cần thiết.</summary>
        public static int FormatNumber(long value, char[] destination, bool compact)
        {
            if (compact)
            {
                long abs = value < 0 ? -value : value;
                if (abs >= 1_000_000_000L)
                    return WriteCompact(value, 1_000_000_000L, 'B', destination);
                if (abs >= 1_000_000L)
                    return WriteCompact(value, 1_000_000L, 'M', destination);
                if (abs >= 10_000L)
                    return WriteCompact(value, 1_000L, 'K', destination);
            }

            if (value.TryFormat(destination, out int written))
                return written;
            return 0;
        }

        private static int WriteCompact(long value, long unit, char suffix, char[] dst)
        {
            bool negative = value < 0;
            long abs = negative ? -value : value;
            long whole = abs / unit;
            long tenth = (abs % unit) / (unit / 10);

            int pos = 0;
            if (negative) dst[pos++] = '-';

            if (!whole.TryFormat(dst.AsSpan(pos), out int wLen)) return 0;
            pos += wLen;

            if (tenth > 0 && pos + 2 < dst.Length)
            {
                dst[pos++] = '.';
                dst[pos++] = (char)('0' + tenth);
            }

            if (pos < dst.Length) dst[pos++] = suffix;
            return pos;
        }
    }
}
