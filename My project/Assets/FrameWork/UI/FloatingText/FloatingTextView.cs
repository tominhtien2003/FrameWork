using UnityEngine;
using TMPro;

namespace FrameWork
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI), typeof(CanvasGroup))]
    public sealed class FloatingTextView : PoolItem
    {
        private TextMeshProUGUI label;
        // CanvasGroup làm mờ cả chữ chính và các submesh do font dự phòng của TMP tạo ra.
        private CanvasGroup fadeGroup;
        private RectTransform rect;
        // Lưu giao diện gốc để lần sử dụng sau không bị giữ màu hoặc cỡ chữ của lần trước.
        private Color baseColor;
        private float baseFontSize;
        private Vector2 baseSize;
        // Dữ liệu riêng của lượt hiển thị hiện tại.
        private Vector2 origin;
        private Vector2 movement;
        private float elapsed;
        private float inverseDuration;
        private float fadeStart;
        private float inverseFadeDuration;
        
        public override void OnInit()
        {
            label = GetComponent<TextMeshProUGUI>();
            fadeGroup = GetComponent<CanvasGroup>();
            fadeGroup.alpha = 1f;
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = false;
            rect = (RectTransform)transform;
            baseColor = label.color;
            baseFontSize = label.fontSize;
            // Chữ chỉ để hiển thị: không chặn thao tác UI, không phân tích rich text, không tự đổi cỡ.
            label.raycastTarget = false;
            label.richText = false;
            label.enableAutoSizing = false;
            // Đặt anchor tại pivot của manager để anchoredPosition trùng với tọa độ local truyền vào.
            rect.anchorMin = rect.anchorMax = ((RectTransform)rect.parent).pivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            baseSize = rect.sizeDelta;
        }

        /// <summary>Đặt lại dữ liệu và giao diện cho một lượt hiển thị mới sau khi lấy chữ từ pool.</summary>
        internal void Play(string content, Vector2 position, Color? color, int fontSize, Vector2 offset, float duration, float startFade,
            Vector2? size, float scale)
        {
            origin = position;
            movement = offset;
            elapsed = 0f;
            // Tính sẵn nghịch đảo để mỗi frame dùng phép nhân khi tính tiến độ.
            inverseDuration = 1f / duration;
            fadeStart = startFade;
            inverseFadeDuration = 1f / (1f - startFade);
            rect.anchorMin = rect.anchorMax = ((RectTransform)rect.parent).pivot;
            rect.anchoredPosition3D = new Vector3(position.x, position.y, 0f);
            // Đặt lại scale và rotation để các lần sử dụng không ảnh hưởng lẫn nhau.
            rect.sizeDelta = size.HasValue ? Vector2.Max(Vector2.one, size.Value) : baseSize;
            rect.localScale = Vector3.one * Mathf.Max(0f, scale);
            rect.localRotation = Quaternion.identity;
            label.fontSize = fontSize > 0 ? fontSize : baseFontSize;
            Color tint = color ?? baseColor;
            if (!label.color.Equals(tint)) label.color = tint;
            label.SetText(content);
        }

        /// <summary>Manager gọi mỗi frame, truyền số giây đã trôi qua từ frame trước.</summary>
        internal void Advance(float deltaTime)
        {
            // Nếu chữ bị tắt ngoài luồng bình thường, không giữ slot đó ở trạng thái đang sử dụng.
            if (!gameObject.activeInHierarchy)
            {
                ReturnToPool();
                return;
            }

            if (deltaTime <= 0f) return;

            elapsed += deltaTime;
            // Chuẩn hóa thời gian về khoảng 0..1; đạt 1 là hết thời gian sống.
            float progress = Mathf.Clamp01(elapsed * inverseDuration);
            if (progress >= 1f)
            {
                ReturnToPool();
                return;
            }

            // Ease-out bậc hai: chữ bay nhanh lúc đầu rồi chậm dần khi gần đích.
            float remaining = 1f - progress;
            float eased = 1f - remaining * remaining;
            if (movement.x != 0f || movement.y != 0f)
                rect.anchoredPosition = origin + movement * eased;
            // Trước fadeStart giữ nguyên độ rõ; sau đó giảm alpha từ 1 về 0.
            // Alpha của CanvasGroup nhân với alpha màu chữ, không thay label.color mỗi frame.
            // Nhờ vậy các ký tự dùng font dự phòng cũng mờ cùng chữ chính.
            if (progress > fadeStart)
                fadeGroup.alpha = Mathf.Clamp01(remaining * inverseFadeDuration);
        }

        /// <summary>Pool gọi trước khi tắt object: xóa nội dung và khôi phục alpha cho lượt sau.</summary>
        public override void OnReturn()
        {
            label.text = string.Empty;
            if (fadeGroup.alpha != 1f) fadeGroup.alpha = 1f;
        }
    }
}

