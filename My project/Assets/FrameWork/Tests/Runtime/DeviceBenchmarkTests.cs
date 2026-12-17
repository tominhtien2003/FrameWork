using System;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public class DeviceBenchmarkTests
    {
        [Test]
        public void PercentilesUseNearestRank()
        {
            var samples = new double[20];
            for (int i = 0; i < samples.Length; i++) samples[i] = 20 - i;
            Assert.AreEqual(10, DeviceBenchmark.Percentile(samples, 50));
            Assert.AreEqual(19, DeviceBenchmark.Percentile(samples, 95));
            Assert.AreEqual(20, DeviceBenchmark.Percentile(samples, 100));
        }

        [Test]
        public void MissingCounterIsNotReportedAsZero()
        {
            var report = JsonUtility.FromJson<DeviceBenchmark.Report>(JsonUtility.ToJson(new DeviceBenchmark.Report()));
            Assert.AreEqual(-1, report.peakGcBytesPerFrame);
            Assert.AreEqual(-1, report.peakSystemBytes);
            Assert.AreEqual(-1, report.mainThreadP95Ms);
            Assert.Throws<ArgumentException>(() => DeviceBenchmark.Percentile(Array.Empty<double>(), 95));
            Assert.Throws<ArgumentOutOfRangeException>(() => DeviceBenchmark.Percentile(new[] { 1d }, 0));
        }
    }
}
