using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace FrameWork.Tests
{
    public class IndicatorExtensionTests
    {
        private GameObject root;
        private IndicatorAction action;
        private IndicatorButtonView view;
        private PointerEventData pointer;
        private int starts, completions, canceled, activations;
        private float progress;

        [SetUp]
        public void Create()
        {
            root = new GameObject("Interaction");
            action = root.AddComponent<IndicatorAction>();
            SetField("isHold", true);
            SetField("holdDuration", 0.01f);
            starts = completions = canceled = activations = 0;
            progress = 0f;
            action.HoldStarted += _ => starts++;
            action.HoldCompleted += _ => completions++;
            action.HoldCanceled += _ => canceled++;
            action.HoldProgress += (_, value) => progress = value;
            action.Activated += _ => activations++;
            view = root.AddComponent<IndicatorButtonView>();
            view.Bind(action, null);
            view.SetVisible(true);
            pointer = new PointerEventData(null) { pointerId = 7 };
        }

        private void SetField(string name, object value) =>
            typeof(IndicatorAction).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(action, value);

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(root);

        [UnityTest]
        public IEnumerator HoldingThroughCooldownResumesAfterExpiry()
        {
            action.SetHoldRepeat(true, 0.02f);
            action.SetCooldown(0.15f);
            float first = 0f;
            action.Activated += _ =>
            {
                if (activations == 1) first = Time.time;
                else Assert.GreaterOrEqual(Time.time - first, 0.149f);
            };
            view.OnPointerDown(pointer);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (activations < 2 && Time.realtimeSinceStartup < deadline) yield return null;
            view.OnPointerUp(pointer);
            Assert.AreEqual(2, activations);
            Assert.AreEqual(2, completions);
        }

        [UnityTest]
        public IEnumerator HideOnActivateClosesOnceAndStopsRepeat()
        {
            SetField("hideOnActivate", true);
            action.SetHoldRepeat(true, 0.02f);
            int closes = 0;
            view.Bind(action, () =>
            {
                closes++;
                view.SetVisible(false);
            });
            view.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return null;
            Assert.AreEqual(1, closes);
            Assert.AreEqual(1, activations);
            Assert.AreEqual(1, completions);
        }

        [Test]
        public void CooldownSurvivesRebindingAndOnlyFollowsSuccess()
        {
            action.SetCooldown(10f);
            action.SetAvailable(false);
            Assert.IsFalse(action.TryActivate());
            Assert.IsFalse(action.IsCoolingDown);
            action.SetAvailable(true);
            Assert.IsTrue(action.TryActivate());
            view.Clear();
            view.Bind(action, null);
            Assert.IsTrue(action.IsCoolingDown);
            Assert.Greater(action.CooldownRemaining, 0f);
            Assert.IsFalse(action.TryActivate());
            Assert.AreEqual(1, activations);
        }

        [Test]
        public void OnlyPressOwnerCanCancelAndExitCancelsOnce()
        {
            view.OnPointerDown(pointer);
            view.OnPointerExit(new PointerEventData(null) { pointerId = 8 });
            Assert.AreEqual(0, canceled);
            view.OnPointerExit(pointer);
            view.OnPointerUp(pointer);
            view.OnPointerClick(pointer);
            Assert.AreEqual(1, starts);
            Assert.AreEqual(1, canceled);
            Assert.AreEqual(0, completions);
            Assert.AreEqual(0, activations);
        }

        [Test]
        public void DisablingActionCancelsWithoutResumingAfterEnable()
        {
            view.OnPointerDown(pointer);
            action.SetAvailable(false);
            action.SetAvailable(true);
            view.OnPointerUp(pointer);
            Assert.AreEqual(1, canceled);
            Assert.AreEqual(0, activations);
        }

        [UnityTest]
        public IEnumerator ExistingHoldCompletesOnceWithoutRepeat()
        {
            view.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return null;
            view.OnPointerUp(pointer);
            view.OnPointerClick(pointer);
            Assert.AreEqual(1, starts);
            Assert.AreEqual(1, activations);
            Assert.AreEqual(1, completions);
            Assert.AreEqual(0, canceled);
            Assert.AreEqual(1f, progress, 0.001f);
        }

        [UnityTest]
        public IEnumerator RepeatStopsOnReleaseAndDoesNotBurst()
        {
            action.SetHoldRepeat(true, 0.02f);
            int lastFrame = -1;
            action.Activated += _ =>
            {
                Assert.AreNotEqual(lastFrame, Time.frameCount);
                lastFrame = Time.frameCount;
            };
            view.OnPointerDown(pointer);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (activations < 3 && Time.realtimeSinceStartup < deadline) yield return null;
            view.OnPointerUp(pointer);
            Assert.AreEqual(3, completions);
            Assert.AreEqual(starts, completions + canceled);
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.AreEqual(3, activations);
        }

        [UnityTest]
        public IEnumerator RebindDuringProgressCannotActivateReplacement()
        {
            var replacement = root.AddComponent<IndicatorAction>();
            int otherCalls = 0;
            replacement.Activated += _ => otherCalls++;
            action.HoldProgress += (_, value) =>
            {
                if (value >= 1f) view.Bind(replacement, null);
            };
            view.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(0.12f);
            yield return null;
            Assert.AreSame(replacement, view.Action);
            Assert.AreEqual(1, canceled);
            Assert.AreEqual(0, activations + otherCalls);
        }

        [Test]
        public void CancelCallbackCanBindAnotherInteractableHold()
        {
            var replacement = root.AddComponent<IndicatorAction>();
            typeof(IndicatorAction).GetField("isHold", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(replacement, true);
            int newStarts = 0;
            replacement.HoldStarted += _ => newStarts++;
            action.HoldCanceled += _ => view.Bind(replacement, null);
            view.OnPointerDown(pointer);
            action.SetAvailable(false);
            Assert.AreEqual(1, canceled);
            Assert.AreSame(replacement, view.Action);
            Assert.IsTrue(view.GetComponent<CanvasGroup>().interactable);
            view.OnPointerDown(pointer);
            Assert.AreEqual(1, newStarts);
            view.OnPointerUp(pointer);
        }

        private ArrowIndicator CreateArrows(out RectTransform rect)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            canvas.transform.SetParent(root.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var panel = new GameObject("Arrows", typeof(RectTransform));
            panel.transform.SetParent(canvas.transform, false);
            rect = (RectTransform)panel.transform;
            rect.sizeDelta = new Vector2(800f, 600f);
            var arrows = panel.AddComponent<ArrowIndicator>();
            var cameraHost = new GameObject("Camera", typeof(Camera));
            cameraHost.transform.SetParent(root.transform, false);
            arrows.WorldCamera = cameraHost.GetComponent<Camera>();
            return arrows;
        }

        private static int VisibleMarkers(RectTransform rect)
        {
            int visible = 0;
            foreach (Transform child in rect)
                if (child.gameObject.activeInHierarchy) visible++;
            return visible;
        }

        [Test]
        public void OverlappingArrowsKeepOneMarkerAfterLeaderRemoval()
        {
            var arrows = CreateArrows(out var rect);
            Transform first = null;
            for (int i = 0; i < 10; ++i)
            {
                var target = new GameObject("Target " + i).transform;
                target.SetParent(root.transform, false);
                target.position = new Vector3(100f, 0f, 1f) * (i + 1);
                if (i == 0) first = target;
                Assert.IsTrue(arrows.Track(target));
            }
            arrows.Refresh();
            Assert.AreEqual(10, arrows.Count);
            Assert.AreEqual(1, VisibleMarkers(rect));
            Assert.IsTrue(arrows.Untrack(first));
            arrows.Refresh();
            Assert.AreEqual(9, arrows.Count);
            Assert.AreEqual(1, VisibleMarkers(rect));
        }

        [Test]
        public void ArrowTracksWithoutManagerAndReleasesMarkers()
        {
            var arrows = CreateArrows(out var rect);
            var target = new GameObject("Target").transform;
            target.SetParent(root.transform, false);
            target.position = new Vector3(100f, 0f, 1f);
            Assert.IsTrue(arrows.Track(target));
            arrows.Track(target);
            arrows.Refresh();
            Assert.AreEqual(1, arrows.Count);
            Assert.Greater(rect.childCount, 0);
            var marker = (RectTransform)rect.GetChild(0);
            Assert.IsTrue(marker.gameObject.activeSelf);
            Assert.Greater(marker.localPosition.x, 0f);
            target.position = new Vector3(-100f, 0f, -1f);
            arrows.Refresh();
            Assert.Less(marker.localPosition.x, 0f);
            Assert.IsTrue(arrows.Untrack(target));
            Assert.AreEqual(0, arrows.Count);
            Assert.IsTrue(arrows.Track(target));
            Object.DestroyImmediate(target.gameObject);
            arrows.Refresh();
            Assert.AreEqual(0, arrows.Count);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator PlaygroundLoadsHudAndStyledMarkers()
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath("0cabecf69d5e4fa6a641a352ec8230d7");
            Assert.IsNotEmpty(path);
            var options = new UnityEngine.SceneManagement.LoadSceneParameters(
                UnityEngine.SceneManagement.LoadSceneMode.Additive);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, options);
            try
            {
                yield return null;
                ArrowIndicator hud = null;
                foreach (var obj in scene.GetRootGameObjects())
                    if (obj.TryGetComponent<ArrowIndicator>(out var candidate)) hud = candidate;
                Assert.IsNotNull(hud);
                Assert.AreEqual(8, hud.Count);
                hud.Refresh();
                var marker = hud.GetComponentInChildren<ArrowMarkerView>();
                Assert.IsNotNull(marker);
                Assert.IsNotNull(marker.GetComponentInChildren<UnityEngine.UI.Image>().sprite);
                foreach (var graphic in hud.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                    Assert.IsFalse(graphic.raycastTarget);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;
        }
#endif

        private static void AssertTint(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 0.001f);
            Assert.AreEqual(expected.g, actual.g, 0.001f);
            Assert.AreEqual(expected.b, actual.b, 0.001f);
            Assert.Greater(actual.a, 0f);
        }

        [Test]
        public void OffscreenStyleIsPerTargetAndResetWhenMarkerIsReused()
        {
            var arrows = CreateArrows(out var rect);
            var right = new GameObject("Right").transform;
            var left = new GameObject("Left").transform;
            right.SetParent(root.transform, false);
            left.SetParent(root.transform, false);
            right.position = new Vector3(100, 0, 1);
            left.position = new Vector3(-100, 0, 1);
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
            try
            {
                Assert.IsFalse(arrows.SetStyle(right, sprite, Color.red));
                Assert.AreEqual(0, arrows.Count);
                Assert.IsTrue(arrows.Track(right, sprite, Color.red));
                Assert.IsTrue(arrows.Track(left, sprite, Color.blue));
                arrows.Refresh();
                Assert.AreEqual(2, VisibleMarkers(rect));
                var marker = rect.GetChild(0);
                var icon = marker.Find("Icon").GetComponent<UnityEngine.UI.Image>();
                var arrow = marker.GetComponentInChildren<ArrowGlyph>();
                var label = marker.GetComponentInChildren<TMPro.TMP_Text>();
                var other = rect.GetChild(1).Find("Icon").GetComponent<UnityEngine.UI.Image>();
                Assert.IsTrue(icon.isActiveAndEnabled && arrow.isActiveAndEnabled);
                Assert.AreSame(sprite, icon.sprite);
                AssertTint(Color.red, icon.color);
                AssertTint(Color.red, arrow.color);
                AssertTint(Color.white, label.color);
                Assert.IsTrue(arrows.SetStyle(right, sprite, Color.green));
                arrows.Refresh();
                AssertTint(Color.green, icon.color);
                AssertTint(Color.green, arrow.color);
                AssertTint(Color.white, label.color);
                AssertTint(Color.blue, other.color);

                Assert.IsTrue(arrows.Untrack(right));
                Assert.IsFalse(arrows.SetStyle(right, sprite, Color.red));
                Assert.IsTrue(arrows.Track(right));
                arrows.Refresh();
                Assert.AreEqual(2, rect.childCount);
                Assert.IsTrue(arrow.isActiveAndEnabled);
                Assert.IsFalse(icon.isActiveAndEnabled);
                Assert.IsNull(icon.sprite);
                var tint = typeof(ArrowIndicator).GetField("tint", BindingFlags.Instance | BindingFlags.NonPublic);
                AssertTint((Color)tint.GetValue(arrows), arrow.color);
                AssertTint(Color.blue, other.color);
            }
            finally { Object.DestroyImmediate(sprite); }
        }

        private Transform NewTarget(Vector3 position)
        {
            var target = new GameObject("Target").transform;
            target.SetParent(root.transform, false);
            target.position = position;
            return target;
        }

        [Test]
        public void GroupedMarkerSplitsWithLatestStyleAndNoStaleCount()
        {
            var arrows = CreateArrows(out var rect);
            var a = NewTarget(new Vector3(100, 0, 1));
            var b = NewTarget(a.position);
            arrows.Track(a, null, Color.red);
            arrows.Track(b, null, Color.blue);
            arrows.Refresh();
            Assert.AreEqual(1, VisibleMarkers(rect));
            var label = rect.GetChild(0).GetComponentInChildren<TMPro.TMP_Text>();
            StringAssert.Contains("+1", label.text);
            Assert.IsTrue(arrows.SetStyle(b, null, Color.green));
            arrows.Refresh();
            Assert.AreEqual(1, VisibleMarkers(rect));
            b.position = new Vector3(-100, 0, 1);
            arrows.Refresh();
            Assert.AreEqual(2, VisibleMarkers(rect));
            StringAssert.DoesNotContain("+", label.text);
            AssertTint(Color.red, rect.GetChild(0).GetComponentInChildren<ArrowGlyph>().color);
            AssertTint(Color.green, rect.GetChild(1).GetComponentInChildren<ArrowGlyph>().color);
        }

        [Test]
        public void ReactivatingTargetRestoresMarkerAtNewPosition()
        {
            var arrows = CreateArrows(out var rect);
            var target = NewTarget(new Vector3(100, 0, 1));
            arrows.Track(target);
            arrows.Refresh();
            Assert.AreEqual(1, VisibleMarkers(rect));
            target.gameObject.SetActive(false);
            arrows.Refresh();
            Assert.AreEqual(0, VisibleMarkers(rect));
            Assert.AreEqual(1, arrows.Count);
            target.position = new Vector3(-100, 0, 1);
            target.gameObject.SetActive(true);
            arrows.Refresh();
            Assert.AreEqual(1, VisibleMarkers(rect));
            Assert.Less(rect.GetChild(0).localPosition.x, 0f);
        }

        [Test]
        public void ResizeAndCameraSwapReprojectStationaryTarget()
        {
            var arrows = CreateArrows(out var rect);
            arrows.Track(NewTarget(new Vector3(100, 0, 1)));
            arrows.Refresh();
            var marker = rect.GetChild(0);
            float right = marker.localPosition.x;
            rect.sizeDelta = new Vector2(240, 260);
            arrows.Refresh();
            Assert.AreEqual(1, VisibleMarkers(rect));
            Assert.That(marker.localPosition.x, Is.InRange(1f, 120f));
            Assert.Less(marker.localPosition.x, right);
            var camera = NewTarget(Vector3.zero).gameObject.AddComponent<Camera>();
            camera.transform.rotation = Quaternion.Euler(0, 180, 0);
            arrows.WorldCamera = camera;
            arrows.Refresh();
            Assert.AreEqual(1, VisibleMarkers(rect));
            Assert.Less(marker.localPosition.x, 0f);
        }

        private sealed class SwappingTarget : IndicatorTarget
        {
            public IndicatorTarget Replacement;

            public override bool CanInteract(Transform observer)
            {
                Unregister();
                Replacement.Register();
                return false;
            }
        }

        [Test]
        public void RegistrationChangesDuringScanApplyToNextSnapshot()
        {
            root.transform.position = new Vector3(23000, 10000, 12000);
            var manager = root.AddComponent<IndicatorManager>();
            manager.Observer = root.transform;
            var next = NewTarget(root.transform.position).gameObject;
            next.AddComponent<IndicatorAction>();
            var replacement = next.AddComponent<IndicatorTarget>();
            replacement.Unregister();
            var original = NewTarget(root.transform.position).gameObject.AddComponent<SwappingTarget>();
            original.Replacement = replacement;
            var scan = typeof(IndicatorManager).GetMethod("FindNearestTarget",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNull(scan.Invoke(manager, null));
            Assert.AreSame(replacement, scan.Invoke(manager, null));
            replacement.Unregister();
            Assert.IsNull(scan.Invoke(manager, null));
        }

        [TestCase(270, 480)]
        [TestCase(480, 270)]
        public void EightDirectionsStayInsidePaddedPanelBeforeAndBehindCamera(int width, int height)
        {
            var arrows = CreateArrows(out var panel);
            panel.sizeDelta = new Vector2(width, height);
            var target = NewTarget(Vector3.zero);
            Assert.IsTrue(arrows.Track(target));
            var corners = new Vector3[4];
            const float inset = 16f - 0.01f;
            foreach (int depth in new[] { 1, -1 })
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                target.position = new Vector3(direction.x * 100f, direction.y * 100f, depth);
                arrows.Refresh();
                string context = $"Panel {width}x{height}, depth {depth}, angle {i * 45}";
                Assert.AreEqual(1, VisibleMarkers(panel), context);
                var marker = (RectTransform)panel.GetChild(0);
                Assert.Greater(Vector2.Dot(direction, marker.localPosition), 0f, context);
                marker.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector3 local = panel.InverseTransformPoint(corner);
                    Assert.That(local.x, Is.InRange(panel.rect.xMin + inset, panel.rect.xMax - inset), context);
                    Assert.That(local.y, Is.InRange(panel.rect.yMin + inset, panel.rect.yMax - inset), context);
                }
            }
        }
    }
}
