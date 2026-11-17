using UnityEngine;
using UnityEngine.Rendering;

namespace FrameWork
{

    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public class TutorialPathVisual : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private Color color = new Color32(0x47, 0xFF, 0x00, 0xFF);
        [SerializeField, Min(0.05f)] private float width = 0.32f;
        [SerializeField, Min(0.1f)] private float textureTileLength = 0.8f;
        [SerializeField, Min(0f)] private float scrollSpeed = 0.72f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.2f;
        [SerializeField, Range(0f, 0.2f)] private float pulseAmount = 0.04f;
        [SerializeField, Min(0f)] private float pulseSpeed = 0.65f;

        private static readonly int ScrollSpeedId = Shader.PropertyToID("_ScrollSpeed");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int PulseAmountId = Shader.PropertyToID("_PulseAmount");
        private static readonly int PulseSpeedId = Shader.PropertyToID("_PulseSpeed");
        private MaterialPropertyBlock _properties;
        private float _opacity;

        private void OnEnable()
        {
            _opacity = 0f;
            ApplyStyle();
        }

        private void LateUpdate()
        {
            if (line == null) return;
            if (line.positionCount == 0)
            {
                if (_opacity > 0f) SetOpacity(0f);
                return;
            }
            if (_opacity >= 1f) return;
            SetOpacity(fadeInDuration <= 0f ? 1f :
                Mathf.MoveTowards(_opacity, 1f, Time.unscaledDeltaTime / fadeInDuration));
        }

        private void SetOpacity(float opacity)
        {
            _opacity = opacity;
            if (_properties == null) _properties = new MaterialPropertyBlock();
            line.GetPropertyBlock(_properties);
            _properties.SetFloat(OpacityId, _opacity * _opacity * (3f - 2f * _opacity));
            line.SetPropertyBlock(_properties);
        }

        private void Awake()
        {
            if (line == null) line = GetComponent<LineRenderer>();
            ApplyStyle();
        }

        [ContextMenu("Apply Path Style")]
        public void ApplyStyle()
        {
            if (line == null) line = GetComponent<LineRenderer>();
            if (line == null) return;
            // TransformZ làm dải mũi tên nằm trên sàn thay vì xoay theo camera.
            // Line dùng world-space nên xoay renderer không đổi vị trí đường NavMesh.
            line.alignment = LineAlignment.TransformZ;
            line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.textureMode = LineTextureMode.Tile;
            float tileLength = Mathf.Max(0.1f, textureTileLength);
            line.textureScale = new Vector2(1f / tileLength, 1f);
            line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
            line.widthMultiplier = Mathf.Max(0.05f, width);
            line.startColor = color;
            line.endColor = color;
            line.numCornerVertices = 4;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            // PropertyBlock giữ material Path dùng chung; không gọi line.material
            // vì Unity sẽ tạo bản sao material. Chỉ cấp phát một block rồi dùng lại.
            if (_properties == null) _properties = new MaterialPropertyBlock();
            line.GetPropertyBlock(_properties);
            _properties.SetFloat(ScrollSpeedId, Mathf.Max(0f, scrollSpeed) / tileLength);
            _properties.SetFloat(OpacityId, _opacity * _opacity * (3f - 2f * _opacity));
            _properties.SetFloat(PulseAmountId, Mathf.Clamp(pulseAmount, 0f, 0.2f));
            _properties.SetFloat(PulseSpeedId, Mathf.Max(0f, pulseSpeed));
            line.SetPropertyBlock(_properties);
        }
    }

}
