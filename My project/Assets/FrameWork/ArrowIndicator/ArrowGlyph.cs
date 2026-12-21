using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    [AddComponentMenu("")]
    public sealed class ArrowGlyph : MaskableGraphic
    {
        private bool arrow;

        internal void SetArrow(bool value)
        {
            if (arrow == value) return;
            arrow = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var half = rectTransform.rect.size * .5f;
            mesh.AddVert(new Vector3(0, half.y), color, Vector2.zero);
            mesh.AddVert(new Vector3(half.x, arrow ? -half.y : 0), color, Vector2.zero);
            mesh.AddVert(new Vector3(0, arrow ? -.46f * half.y : -half.y), color, Vector2.zero);
            mesh.AddVert(new Vector3(-half.x, arrow ? -half.y : 0), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }
}
