using FrameWork;
using System;
using System.Collections;
using System.Linq;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

public sealed class AllocationReportTests
{
    [Test]
    public void AggregationCountsZeroAllocationFramesAndPeakCorrectly()
    {
        var data = new AllocationReportData { Frames = 4 };
        data.Add(1, "Main", "Caller", "Stack", "Assets/Test.cs", 20, true, 100);
        data.Add(1, "Main", "Caller", "Stack", "Assets/Test.cs", 20, true, 50);
        data.Add(3, "Main", "Caller", "Stack", "Assets/Test.cs", 20, true, 30);
        Assert.AreEqual(1, data.Rows.Count);
        var row = data.Rows[0];
        Assert.AreEqual(180, row.Bytes); Assert.AreEqual(3, row.Calls);
        Assert.AreEqual(2, row.ActiveFrames); Assert.AreEqual(150, row.PeakFrameBytes);
        Assert.AreEqual(45, data.BytesPerFrame(row)); Assert.AreEqual(0.75, data.CallsPerFrame(row));
    }

    [Test]
    public void ThreadsStacksAndContextAreNotMixed()
    {
        var data = new AllocationReportData();
        data.Add(1, "Main", "A", "Same", null, 0, true, 10);
        data.Add(1, "Worker", "A", "Same", null, 0, true, 20);
        data.Add(1, "Main", "A", "Same", null, 0, false, 30);
        data.Add(1, "Main", "A", "Different", null, 0, true, 40);
        Assert.AreEqual(4, data.Rows.Count); Assert.AreEqual(100, data.Bytes);
        Assert.AreEqual(1, data.MissingStacks);
    }

    [Test]
    public void UnknownOrNegativeSizesAreNotInventedAsKnownBytes()
    {
        var data = new AllocationReportData();
        data.Add(1, "Main", "A", "A", null, 0, false, null);
        data.Add(1, "Main", "A", "A", null, 0, false, -1);
        Assert.AreEqual(0, data.Bytes); Assert.AreEqual(2, data.UnknownSizes);
        Assert.AreEqual(2, data.Calls); Assert.AreEqual(2, data.Rows[0].UnknownSizes);
        Assert.AreEqual(0, data.BytesPerFrame(data.Rows[0]));
    }

    [Test]
    public void CsvEscapesStackAndUsesInvariantAverages()
    {
        var data = new AllocationReportData { Frames = 2 };
        data.Add(1, "Main", "A,\"B", "Line1\nLine2", null, 0, true, 5);
        string csv = data.Csv(data.Rows);
        StringAssert.Contains("\"A,\"\"B\"", csv);
        StringAssert.Contains("2.500", csv);
        StringAssert.Contains("\"Line1\nLine2\"", csv);
    }

    [Test]
    public void SourceLookupDoesNotInventMissingFiles()
    {
        Assert.IsNull(AllocationReportData.LocalSource(null));
        Assert.IsNull(AllocationReportData.LocalSource("Assets/DefinitelyMissing_SourceFile_AllocationReport.cs"));
        Assert.IsNull(AllocationReportData.LocalSource("Z:/MissingProject/Assets/DefinitelyMissing_SourceFile_AllocationReport.cs"));
    }

    [Test]
    public void ReaderRejectsInvalidRangesAndCanBeDisposedBeforeReading()
    {
        Assert.Throws<ArgumentException>(() => new AllocationReportReader(-1, 10, false));
        Assert.Throws<ArgumentException>(() => new AllocationReportReader(10, 9, false));
        var reader = new AllocationReportReader(0, 0, false);
        reader.Dispose(); reader.Step(); Assert.IsTrue(reader.Done);
    }

    [UnityTest]
    public IEnumerator WindowOpensAndDoesNotStartRecording()
    {
        bool before = ProfilerDriver.enabled;
        bool stacks = Profiler.enableAllocationCallstacks;
        var window = EditorWindow.GetWindow<AllocationCallsiteReportWindow>();
        try
        {
            window.Show(); window.Repaint(); yield return null;
            window.Repaint(); yield return null;
            Assert.AreEqual(before, ProfilerDriver.enabled);
            Assert.AreEqual(stacks, Profiler.enableAllocationCallstacks);
            LogAssert.NoUnexpectedReceived();
        }
        finally { window.Close(); }
    }

    [UnityTest]
    public IEnumerator ReadsRealGcAllocMetadataAndFallbackSamplePath() => ReadCapture(false);

    [UnityTest]
    public IEnumerator ReadsRealCallStacksAndResolvesMethods() => ReadCapture(true);

    private IEnumerator ReadCapture(bool withStacks)
    {
        bool before = ProfilerDriver.enabled;
        bool editor = ProfilerDriver.profileEditor;
        bool stacks = Profiler.enableAllocationCallstacks;
        bool cpu = ProfilerDriver.IsAreaEnabled(ProfilerArea.CPU);
        int oldLast = ProfilerDriver.lastFrameIndex;
        AllocationReportReader reader = null;
        try
        {
            ProfilerDriver.profileEditor = true;
            ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU, true);
            Profiler.enableAllocationCallstacks = withStacks;
            ProfilerDriver.enabled = true;
            yield return null;
            // Chờ Profiler nhận frame đầu tiên, tránh mất phần đầu capture khi chạy cả bộ test.
            for (int wait = 0; wait < 20 && ProfilerDriver.lastFrameIndex <= oldLast; wait++) yield return null;
            for (int frame = 0; frame < 3; frame++)
            {
                Profiler.BeginSample("AllocationReport.KnownAllocations");
                try { for (int count = 0; count < 4; count++) GC.KeepAlive(new byte[8192]); }
                finally { Profiler.EndSample(); }
                yield return null;
            }
            yield return null;
            yield return null;
            ProfilerDriver.enabled = false;
            yield return null;
            for (int wait = 0; wait < 10 && ProfilerDriver.lastFrameIndex <= oldLast; wait++) yield return null;
            int first = Math.Max(ProfilerDriver.firstFrameIndex, oldLast + 1);
            int last = ProfilerDriver.lastFrameIndex;
            Assert.GreaterOrEqual(last, first, "Profiler chưa nhận được frame kiểm thử.");
            reader = new AllocationReportReader(first, last, false);
            for (int step = 0; step < 1000 && !reader.Done; step++) { reader.Step(20); if (!reader.Done) yield return null; }
            Assert.IsTrue(reader.Done);
            if (withStacks)
            {
                var known = reader.Data.Rows.Where(row => row.HasStack && row.Stack.Contains("AllocationReportTests")).ToArray();
                Assert.IsNotEmpty(known, "Không resolve được call stack của phương thức kiểm thử.");
                Assert.GreaterOrEqual(known.Sum(row => row.Bytes), 3 * 4 * 8192);
            }
            else
            {
                var known = reader.Data.Rows.Where(row => row.Stack.Contains("AllocationReport.KnownAllocations")).ToArray();
                Assert.IsNotEmpty(known, "Không tìm thấy allocation được tạo chủ động trong capture.");
                Assert.GreaterOrEqual(known.Sum(row => row.Bytes), 3 * 4 * 8192);
                Assert.IsTrue(known.All(row => !row.HasStack));
            }
            Assert.Greater(reader.Data.Frames, 0);
        }
        finally
        {
            reader?.Dispose(); ProfilerDriver.enabled = before;
            ProfilerDriver.profileEditor = editor; Profiler.enableAllocationCallstacks = stacks;
            ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU, cpu);
        }
    }
}
