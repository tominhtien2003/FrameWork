using UnityEngine;

namespace FrameWork
{
    /// <summary>Fits the camera projection to a fixed design frame without moving the camera.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    [AddComponentMenu("FrameWork/Camera/Camera Aspect Fitter")]
    public sealed class CameraAspectFitter : MonoBehaviour
    {
        public enum FitMode { KeepEntireFrame, KeepWidth, KeepHeight }

        [SerializeField] private Vector2 referenceResolution = new Vector2(720f, 1280f);
        [SerializeField] private FitMode mode = FitMode.KeepEntireFrame;
        [SerializeField, Range(1f, 179f)] private float referenceFieldOfView = 60f;
        [SerializeField, Min(0.001f)] private float referenceOrthographicSize = 5f;
        [SerializeField] private bool previewInEditor = true;
        [SerializeField, Min(0.01f)] private float gizmoDistance = 10f;

        private Camera targetCamera;
        private bool hasOriginalProjection;
        private float lastAspect, lastReference, lastProjection;
        private Vector2 lastResolution;
        private FitMode lastMode;
        private bool lastOrthographic;
        private float originalFieldOfView;
        private float originalOrthographicSize;

        private void Reset()
        {
            targetCamera = GetComponent<Camera>();
            referenceFieldOfView = targetCamera.fieldOfView;
            referenceOrthographicSize = targetCamera.orthographicSize;
        }

        private void OnEnable() => Apply();
        private void LateUpdate() => Apply();
        private void OnValidate()
        {
            // Apply on the next editor update; OnValidate can run during deserialization.
            referenceResolution.x = Sanitize(referenceResolution.x, 720f);
            referenceResolution.y = Sanitize(referenceResolution.y, 1280f);
            referenceFieldOfView = Mathf.Clamp(Sanitize(referenceFieldOfView, 60f), 1f, 179f);
            referenceOrthographicSize = Sanitize(referenceOrthographicSize, 5f);
            gizmoDistance = Sanitize(gizmoDistance, 10f);
        }

        private void OnDisable() => RestoreProjection();

        /// <summary>Recalculates from the reference values, never from the previously fitted projection.</summary>
        public void Apply()
        {
            if (!Application.isPlaying && !previewInEditor)
            {
                RestoreProjection();
                return;
            }

            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (targetCamera == null) return;
            float aspect = targetCamera.aspect;
            if (!IsPositiveFinite(aspect)) return;
            if (!hasOriginalProjection)
            {
                originalFieldOfView = targetCamera.fieldOfView;
                originalOrthographicSize = targetCamera.orthographicSize;
                hasOriginalProjection = true;
            }

            bool ortho = targetCamera.orthographic;
            float reference = ortho ? referenceOrthographicSize : referenceFieldOfView;
            float current = ortho ? targetCamera.orthographicSize : targetCamera.fieldOfView;
            if (aspect == lastAspect && mode == lastMode && referenceResolution.Equals(lastResolution)
                && ortho == lastOrthographic && reference == lastReference && current == lastProjection) return;
            lastAspect = aspect;
            lastResolution = referenceResolution;
            lastMode = mode;
            lastOrthographic = ortho;
            lastReference = reference;
            float scale = CalculateScale(referenceResolution, aspect, mode);
            if (ortho)
                targetCamera.orthographicSize = lastProjection = Mathf.Max(0.001f, referenceOrthographicSize * scale);
            else
                targetCamera.fieldOfView = lastProjection = Mathf.Clamp(2f * Mathf.Atan(
                    Mathf.Tan(referenceFieldOfView * Mathf.Deg2Rad * 0.5f) * scale) * Mathf.Rad2Deg, 1f, 179f);
        }

        public static float CalculateScale(Vector2 resolution, float aspect, FitMode fitMode)
        {
            if (!IsPositiveFinite(resolution.x) || !IsPositiveFinite(resolution.y) || !IsPositiveFinite(aspect))
                return 1f;
            float widthScale = (resolution.x / resolution.y) / aspect;
            switch (fitMode)
            {
                case FitMode.KeepWidth: return widthScale;
                case FitMode.KeepHeight: return 1f;
                default: return Mathf.Max(1f, widthScale);
            }
        }

        private void RestoreProjection()
        {
            if (!hasOriginalProjection) return;
            if (targetCamera != null)
            {
                targetCamera.fieldOfView = originalFieldOfView;
                targetCamera.orthographicSize = originalOrthographicSize;
            }
            hasOriginalProjection = false;
        }

        private static bool IsPositiveFinite(float value) => value > 0f && !float.IsInfinity(value);
        private static float Sanitize(float value, float fallback) => IsPositiveFinite(value) ? value : fallback;

        private void OnDrawGizmosSelected()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (targetCamera == null || referenceResolution.y <= 0f) return;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            float halfHeight = targetCamera.orthographic ? referenceOrthographicSize
                : gizmoDistance * Mathf.Tan(referenceFieldOfView * Mathf.Deg2Rad * 0.5f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(0f, 0f, gizmoDistance),
                new Vector3(2f * halfHeight * referenceResolution.x / referenceResolution.y, 2f * halfHeight, 0f));
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
