using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public class CanvasScalerFitter : MonoBehaviour
    {
        public float height = 1280;
        public float width = 720;

        private Vector2Int screen;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (screen.x != Screen.width || screen.y != Screen.height) Apply();
        }

        private void Apply()
        {
            screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0 || height <= 0f || width <= 0f) return;
            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
                scaler.matchWidthOrHeight = (float)screen.x / screen.y >= width / height ? 1 : 0;
            var canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null)
                canvas.worldCamera = Camera.main;
        }
    }
}
