using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ArrowMarkerView : MonoBehaviour
    {
        [SerializeField] private ArrowGlyph direction;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI distance;

        internal ArrowGlyph Direction => direction;
        internal Image Icon => icon;
        internal TextMeshProUGUI Distance => distance;
    }
}
