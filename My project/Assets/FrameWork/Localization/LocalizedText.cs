using UnityEngine.Scripting.APIUpdating;
using System;
using TMPro;
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    [AddComponentMenu("FrameWork/Localization/Localized Text")]
    [MovedFrom(true, sourceNamespace: "FrameWork", sourceAssembly: "FrameWork.Localization")]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;

        private TMP_Text label;
        private string appliedText;
        private float number;
        private float appliedNumber;
        private bool numberMode;
        private bool appliedNumberMode;

        private TMP_FontAsset originalFont;
        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
            originalFont = label.font;
        }

        private void OnEnable()
        {
            LocalizationManager.Bind(this);
            Refresh();
        }

        private void OnDisable() => LocalizationManager.Unbind(this);

        public void SetKey(string value)
        {
            if (key == value) return;
            key = value;
            RefreshIfActive();
        }

        /// <summary>Điền {0} hoặc {0:0.00} bằng bộ định dạng số của TMP.</summary>
        public void SetNumber(float value)
        {
            // TMP chuyển số sang decimal rồi lấy phần nguyên bằng long.
            if (!(value > long.MinValue && value < long.MaxValue))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (numberMode && number.Equals(value)) return;
            number = value;
            numberMode = true;
            RefreshIfActive();
        }

        public void ClearNumber()
        {
            if (!numberMode) return;
            numberMode = false;
            RefreshIfActive();
        }

        private void RefreshIfActive()
        {
            if (label != null && isActiveAndEnabled) Refresh();
        }

        internal void Refresh()
        {
            var font = LocalizationManager.CurrentFont;
            if (font == null || string.IsNullOrEmpty(key)) font = originalFont;
            if (font != null && label.font != font) label.font = font;
            // Key trống cho phép giữ nội dung thiết kế trên prefab.
            if (string.IsNullOrEmpty(key))
            {
                appliedText = null;
                return;
            }

            bool found = LocalizationManager.TryGet(key, out string translation);
            string text = found ? translation : key;
            bool formatNumber = found && numberMode;
            if (appliedText == text && appliedNumberMode == formatNumber &&
                (!formatNumber || appliedNumber.Equals(number))) return;

            appliedText = text;
            appliedNumberMode = formatNumber;
            appliedNumber = number;
            if (formatNumber)
                label.SetText(text, number);
            else
                label.text = text;
        }
    }
}
