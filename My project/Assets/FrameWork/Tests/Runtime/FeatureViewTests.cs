#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrameWork.Tests
{
    public class FeatureViewTests
    {
        [Test]
        public void BadgeFormatsLargeCountsAndReusesTheLabel()
        {
            using var service = new BadgeService(new[] { "Inbox" });
            var host = new GameObject("Badge");
            host.SetActive(false);
            try
            {
                var visual = new GameObject("Visual", typeof(RectTransform));
                visual.transform.SetParent(host.transform, false);
                var label = visual.AddComponent<TextMeshProUGUI>();
                var badge = host.AddComponent<BadgeView>();
                badge.Configure(visual, label, BadgeDisplayMode.Number, 1234567890);
                badge.Bind("Inbox", service);
                host.SetActive(true);
                service.SetCount("Inbox", int.MaxValue);
                Assert.AreEqual("1234567890+", label.text);
                service.SetCount("Inbox", 1234567890);
                Assert.AreEqual("1234567890", label.text);
                service.SetCount("Inbox", 2);
                Assert.AreEqual("2", label.text);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void IndicatorButtonBindsIconClickHoldAndAuto()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<IndicatorButtonView>(
                "Assets/FrameWork/Indicator/Prefabs/IndicatorButton.prefab");
            Assert.IsNotNull(prefab);
            var view = Object.Instantiate(prefab);
            try
            {
                var action = view.gameObject.AddComponent<IndicatorAction>();
                int calls = 0;
                action.OnActivated.AddListener(() => calls++);
                view.Bind(action, null);
                view.SetVisible(true);
                var visuals = view.transform.Find("Visuals");
                var icon = visuals.Find("Icon Background/Icon").GetComponent<Image>();
                var hold = visuals.Find("Icon Background/Hold Progress").gameObject;
                var auto = visuals.Find("Automatic Progress").gameObject;
                Assert.IsNotNull(icon.sprite);
                Assert.IsNotNull(visuals.Find("Label").GetComponent<TMP_Text>().font);
                Assert.IsFalse(hold.activeSelf || auto.activeSelf);
                var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                view.OnPointerDown(pointer);
                view.OnPointerUp(pointer);
                view.OnPointerClick(pointer);
                Assert.AreEqual(1, calls);
                foreach (var field in new[] { "isHold", "autoPlay" })
                    typeof(IndicatorAction).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(action, true);
                view.Bind(action, null);
                Assert.IsTrue(hold.activeSelf && auto.activeSelf);
                action.SetAvailable(false);
                Assert.IsFalse(hold.activeSelf || auto.activeSelf);
                view.Clear();
                Assert.IsNull(view.Action);
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }
    }
}
#endif
