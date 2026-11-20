using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    /// <summary>Một icon trong pool. Manager cập nhật chung; mỗi icon không có Update/coroutine riêng.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class RewardFlyView : PoolItem
    {
        private Image image;
        private RectTransform rect;
        private RewardFlyManager manager;
        private Vector2 origin;
        private Vector2 scatteredPosition;
        private float elapsed;
        private float delay;
        private float scatterDuration;
        private float inverseScatterDuration;
        private float inverseFlightDuration;
        private float curveHeight;
        private float startScale;
        private float endScale;

        internal RectTransform Target { get; private set; }

        public override void OnInit()
        {
            image = GetComponent<Image>();
            rect = (RectTransform)transform;
            image.raycastTarget = false;
            image.preserveAspect = true;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        internal void Play(RewardFlyManager owner, RectTransform target, Sprite sprite,
            Vector2 position, Vector2 scatterOffset, Vector2 size, float initialScale, float startDelay,
            float burstDuration, float flightDuration, float bend, float finalScale)
        {
            manager = owner;
            Target = target;
            origin = position;
            // Bỏ giai đoạn bung thì bay thẳng từ nguồn, tránh nhảy tức thời ra một điểm ngẫu nhiên.
            scatteredPosition = burstDuration > 0f ? position + scatterOffset : position;
            elapsed = 0f;
            delay = startDelay;
            scatterDuration = burstDuration;
            inverseScatterDuration = burstDuration > 0f ? 1f / burstDuration : 0f;
            inverseFlightDuration = 1f / flightDuration;
            curveHeight = bend;
            startScale = initialScale;
            endScale = initialScale * finalScale;
            rect.anchorMin = rect.anchorMax = ((RectTransform)rect.parent).pivot;
            rect.anchoredPosition3D = new Vector3(position.x, position.y, 0f);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * startScale;
            rect.localRotation = Quaternion.identity;
            image.sprite = sprite;
            image.enabled = delay <= 0f;
        }

        /// <summary>Trả true chỉ khi thật sự đến đích; hủy giữa chừng trả false.</summary>
        internal bool Advance(float deltaTime)
        {
            if (!gameObject.activeInHierarchy || !manager.TryGetTargetPosition(Target, out Vector2 destination))
            {
                ReturnToPool();
                return false;
            }

            elapsed += deltaTime;
            float time = elapsed - delay;
            if (time < 0f) return false;
            if (!image.enabled) image.enabled = true;
            if (time < scatterDuration)
            {
                float progress = time * inverseScatterDuration;
                float remaining = 1f - progress;
                rect.anchoredPosition = Vector2.LerpUnclamped(origin, scatteredPosition, 1f - remaining * remaining);
                return false;
            }

            float flightProgress = Mathf.Clamp01((time - scatterDuration) * inverseFlightDuration);
            if (flightProgress >= 1f)
            {
                rect.anchoredPosition = destination;
                ReturnToPool();
                return true;
            }

            // Đường Bezier bậc hai; tính lại đích mỗi frame để đuổi theo icon ví đang di chuyển.
            float eased = flightProgress * flightProgress;
            Vector2 position = Vector2.LerpUnclamped(scatteredPosition, destination, eased);
            position.y += 2f * (1f - eased) * eased * curveHeight;
            rect.anchoredPosition = position;
            rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, endScale, eased);
            return false;
        }

        public override void OnReturn()
        {
            // Không giữ tham chiếu sprite/đích từ lượt cũ khi icon đã rảnh trong pool.
            image.sprite = null;
            image.enabled = false;
            manager = null;
            Target = null;
            rect.localScale = Vector3.one;
        }
    }
}
