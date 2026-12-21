#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    // Explicit benchmark. No frame, physics simulation or Canvas rebuild inside the timer.
    public sealed class IndicatorPerformanceTests
    {
        private GameObject root;

        [SetUp]
        public void Setup() => root = new GameObject("Indicator measurements");

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(root);

        private Transform Child(string name)
        {
            var item = new GameObject(name).transform;
            item.SetParent(root.transform, false);
            return item;
        }

        private static void Sample(string name, Action step)
        {
            const int iterations = 100;
            var samples = new double[9];
            for (int i = 0; i < 100; i++) step();
            long bytes = 0;
            Stopwatch.GetTimestamp();
            GC.GetAllocatedBytesForCurrentThread();
            for (int batch = 0; batch < samples.Length; batch++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                for (int i = 0; i < iterations; i++) step();
                long end = Stopwatch.GetTimestamp();
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                samples[batch] = (end - start) * 1000000d / Stopwatch.Frequency / iterations;
            }
            Array.Sort(samples);
            UnityEngine.Debug.Log($"HUDPERF {name} median={samples[4]:F3} us/call GC={bytes} B/900 calls");
            Assert.Zero(bytes, name);
        }

        [Test, Category("IndicatorPerformance")]
        public void IndicatorScan()
        {
            var manager = root.AddComponent<IndicatorManager>();
            manager.Observer = root.transform;
            var method = typeof(IndicatorManager).GetMethod("FindNearestTarget", BindingFlags.Instance | BindingFlags.NonPublic);
            var scan = (Func<IndicatorTarget>)method.CreateDelegate(typeof(Func<IndicatorTarget>), manager);
            for (int i = 0; i < 512; i++)
            {
                var item = Child("Candidate");
                item.position = new Vector3(i + 1, 0, 0);
                item.gameObject.AddComponent<IndicatorAction>();
                item.gameObject.AddComponent<IndicatorTarget>();
                if (i == 127) Sample("Indicator128", () => scan());
            }
            Assert.IsNotNull(scan());
            Sample("Indicator512", () => scan());
        }

        [TestCase(16, false, false)]
        [TestCase(64, false, false)]
        [TestCase(64, true, false)]
        [TestCase(64, false, true)]
        [Category("IndicatorPerformance")]
        public void ArrowRefresh(int count, bool moving, bool cluster)
        {
            var camera = Child("Camera").gameObject.AddComponent<Camera>();
            var canvas = new GameObject("HUD", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(root.transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var arrows = canvas.gameObject.AddComponent<ArrowIndicator>();
            arrows.WorldCamera = camera;
            var targets = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                targets[i] = Child("Marker");
                float angle = cluster ? 0 : Mathf.PI * 2f * i / count;
                targets[i].position = new Vector3(30 * Mathf.Cos(angle), 30 * Mathf.Sin(angle), 10);
                arrows.Track(targets[i], null, Color.cyan);
            }
            Canvas.ForceUpdateCanvases();
            arrows.Refresh();
            Assert.IsTrue(canvas.transform.GetChild(0).gameObject.activeSelf);
            int tick = 0;
            Sample($"Arrow{count} moving={moving} cluster={cluster}", () =>
            {
                if (moving) camera.transform.position = new Vector3(Mathf.Sin(++tick * .02f) * 2, 0, 0);
                arrows.Refresh();
            });
        }
    }
}
#endif
