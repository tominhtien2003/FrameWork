using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(menuName = "FrameWork/UI/Theme")]
    public sealed class UITheme : ScriptableObject
    {
        public Color primary = Color.white;
        public Color background = Color.black;
        public Color text = Color.white;
        public TMPro.TMP_FontAsset font;
        [Min(1)] public float fontSize = 32;
    }
}
