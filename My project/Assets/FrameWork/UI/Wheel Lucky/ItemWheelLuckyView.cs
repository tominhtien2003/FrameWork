using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    public class ItemWheelLuckyView : PoolItem
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI txtItem;

        public void Bind(LuckyWheelSlot data)
        {
            if (icon != null)
            {
                icon.sprite = data.Icon;
                icon.enabled = data.Icon != null;
                icon.raycastTarget = false;
            }
            if (txtItem != null)
            {
                txtItem.text = data.Title;
                txtItem.raycastTarget = false;
            }
        }

        public override void OnReturn()
        {
            if (icon != null) { icon.sprite = null; icon.enabled = false; }
            if (txtItem != null) txtItem.text = string.Empty;
        }
    }
}
