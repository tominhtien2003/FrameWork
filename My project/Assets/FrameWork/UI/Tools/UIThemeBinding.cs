using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FrameWork
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class UIThemeBinding : MonoBehaviour
    {
        public enum Role { Primary, Background, Text }
        public UITheme theme;
        public Role role;
        public bool applyTypography;
        private void OnEnable() => Apply();
        [ContextMenu("Apply Theme")]
        public void Apply()
        {
            if (theme == null) return;
            if (TryGetComponent<Graphic>(out var graphic))
                graphic.color = role == Role.Primary ? theme.primary : role == Role.Background ? theme.background : theme.text;
            if (applyTypography && TryGetComponent<TMP_Text>(out var label))
            {
                if (theme.font != null) label.font = theme.font;
                label.fontSize = theme.fontSize;
            }
        }
    }
}
