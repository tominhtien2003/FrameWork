using UnityEngine;
using UnityEngine.UI;

namespace FrameWork.Examples
{
    // Clockwise wedges share the same angular origin as LuckyWheelConfig.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RewardDial : MaskableGraphic
    {
        public LuckyWheelConfig config;
        public bool pointer;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            if (pointer)
            {
                mesh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.zero);
                mesh.AddVert(new Vector3(rect.center.x, rect.yMin), color, Vector2.zero);
                mesh.AddTriangle(0, 1, 2);
                return;
            }
            if (config == null || config.SlotCount == 0) return;
            float r = Mathf.Min(rect.width, rect.height) * 0.5f;
            void Wedge(float radius, float start, float end, Color32 tint, int steps)
            {
                int first = mesh.currentVertCount;
                mesh.AddVert(rect.center, tint, Vector2.zero);
                for (int j = 0; j <= steps; j++)
                {
                    float angle = Mathf.Lerp(start, end, j / (float)steps) * Mathf.Deg2Rad;
                    var p = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                    mesh.AddVert(rect.center + p, tint, Vector2.zero);
                    if (j > 0) mesh.AddTriangle(first, first + j, first + j + 1);
                }
            }
            Color32 gold = new Color32(255, 197, 91, 255);
            Wedge(r, 0, 360, gold, 128);
            for (int i = 0; i < config.SlotCount; i++)
            {
                var span = config.GetAngleRange(i);
                Wedge(r - 5, span.x + 0.4f, span.y - 0.4f, i % 2 == 0 ?
                    new Color32(30, 102, 110, 255) : new Color32(58, 64, 129, 255), 32);
            }
            Wedge(r * 0.21f, 0, 360, gold, 48);
            Wedge(r * 0.16f, 0, 360, new Color32(21, 31, 51, 255), 48);
        }
    }
}
