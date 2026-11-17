using UnityEngine;

namespace FrameWork
{
    // Giá trị số khớp với PrimeTween.Ease để giữ cấu hình Fade đã lưu khi gỡ package PrimeTween.
    public enum UIFallbackEase
    {
        Custom = -1, Default = 0, Linear = 1,
        InSine, OutSine, InOutSine,
        InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic,
        InQuart, OutQuart, InOutQuart,
        InQuint, OutQuint, InOutQuint,
        InExpo, OutExpo, InOutExpo,
        InCirc, OutCirc, InOutCirc,
        InElastic, OutElastic, InOutElastic,
        InBack, OutBack, InOutBack,
        InBounce, OutBounce, InOutBounce
    }

    internal static class UIFallbackEasing
    {
        /// <summary>Tính tiến độ theo kiểu easing mà không phụ thuộc PrimeTween; t được giới hạn từ 0 đến 1.</summary>
        internal static float Evaluate(float t, UIFallbackEase ease)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f || t >= 1f) return t;
            if (ease == UIFallbackEase.Linear) return t;
            if (ease == UIFallbackEase.Default || ease == UIFallbackEase.Custom) ease = UIFallbackEase.OutQuad;
            if (ease == UIFallbackEase.InOutBack)
            {
                const float overshoot = 1.70158f * 1.525f;
                float x = t < 0.5f ? 2f * t : 2f * t - 2f;
                return t < 0.5f ? x * x * ((overshoot + 1f) * x - overshoot) * 0.5f :
                    (x * x * ((overshoot + 1f) * x + overshoot) + 2f) * 0.5f;
            }
            if (ease == UIFallbackEase.InOutElastic)
            {
                float wave = Mathf.Sin((20f * t - 11.125f) * (2f * Mathf.PI / 4.5f));
                return t < 0.5f ? -Mathf.Pow(2f, 20f * t - 10f) * wave * 0.5f :
                    Mathf.Pow(2f, -20f * t + 10f) * wave * 0.5f + 1f;
            }
            int index = (int)ease - (int)UIFallbackEase.InSine;
            if (index < 0 || index > 29) return t;
            // Mỗi nhóm có ba kiểu: In tăng tốc, Out giảm tốc, InOut tăng rồi giảm tốc.
            int family = index / 3;
            int mode = index % 3;
            if (mode == 0) return In(t, family);
            if (mode == 1) return 1f - In(1f - t, family);
            return t < 0.5f ? In(2f * t, family) * 0.5f : 1f - In(2f - 2f * t, family) * 0.5f;
        }

        private static float In(float t, int family)
        {
            switch (family)
            {
                case 0: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case 1: return t * t;
                case 2: return t * t * t;
                case 3: return t * t * t * t;
                case 4: return t * t * t * t * t;
                case 5: return t <= 0f ? 0f : Mathf.Pow(2f, 10f * t - 10f);
                case 6: return 1f - Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                case 7:
                    if (t <= 0f || t >= 1f) return t;
                    return -Mathf.Pow(2f, 10f * t - 10f) * Mathf.Sin((10f * t - 10.75f) * (2f * Mathf.PI / 3f));
                case 8: return 2.70158f * t * t * t - 1.70158f * t * t;
                case 9: return 1f - OutBounce(1f - t);
                default: return t;
            }
        }

        private static float OutBounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
            if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
            t -= 2.625f / d;
            return n * t * t + 0.984375f;
        }
    }
}
