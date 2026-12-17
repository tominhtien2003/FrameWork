using System;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Gắn vào scene cần đo. Mỗi lần bật đo một lượt trên Editor hoặc Development Build.</summary>
    [DisallowMultipleComponent]
    public sealed class DeviceBenchmark : MonoBehaviour
    {
        [SerializeField, Min(2)] int warmupFrames = 60;
        [SerializeField, Range(1, 3600)] int sampleFrames = 300;

        [Serializable]
        public sealed class Report
        {
            public string device, unity, platform;
            public bool editor;
            public int frames;
            public double frameP50Ms, frameP95Ms, mainThreadP50Ms = -1, mainThreadP95Ms = -1;
            public long peakSystemBytes = -1, peakGcBytesPerFrame = -1, gcControlBytes = -1;
        }

        // Nearest rank. Sorting occurs after recording.
        public static double Percentile(double[] samples, int percentile)
        {
            if (samples == null || samples.Length == 0) throw new ArgumentException(nameof(samples));
            if (percentile < 1 || percentile > 100) throw new ArgumentOutOfRangeException(nameof(percentile));
            Array.Sort(samples);
            return samples[(int)Math.Ceiling(samples.Length * (double)percentile / 100) - 1];
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        const int ControlSize = 65536;
        ProfilerRecorder cpu, memory, gc;
        double[] frames, mainThread;
        int index, cpuCount, gcCount, memoryCount;
        Report report;

        static long Read(ProfilerRecorder recorder) =>
            recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;

        void OnEnable()
        {
            index = -Mathf.Max(2, warmupFrames);
            cpuCount = gcCount = memoryCount = 0;
            frames = new double[Mathf.Clamp(sampleFrames, 1, 3600)];
            mainThread = new double[frames.Length];
            report = new Report { device = SystemInfo.deviceModel, unity = Application.unityVersion,
                platform = Application.platform.ToString(), editor = Application.isEditor, frames = frames.Length };
            cpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        void Update()
        {
            if (index < 0)
            {
                // Kiểm tra bộ đếm bằng cấp phát thật trước cửa sổ đo.
                if (index == -2) GC.KeepAlive(new byte[ControlSize]);
                if (index == -1) report.gcControlBytes = Read(gc);
                index++;
                return;
            }
            frames[index] = Time.unscaledDeltaTime * 1000d;
            long duration = Read(cpu);
            if (duration > 0) mainThread[cpuCount++] = duration / 1000000d;
            long ram = Read(memory);
            if (ram > 0)
            {
                memoryCount++;
                report.peakSystemBytes = Math.Max(ram, report.peakSystemBytes);
            }
            long bytes = Read(gc);
            if (bytes >= 0 && report.gcControlBytes >= ControlSize)
            {
                gcCount++;
                report.peakGcBytesPerFrame = Math.Max(bytes, report.peakGcBytesPerFrame);
            }
            if (++index < frames.Length) return;
            enabled = false;
            if (gcCount != index) report.peakGcBytesPerFrame = -1;
            if (memoryCount != index) report.peakSystemBytes = -1;
            report.frameP50Ms = Percentile(frames, 50);
            report.frameP95Ms = Percentile(frames, 95);
            if (cpuCount == index)
            {
                report.mainThreadP50Ms = Percentile(mainThread, 50);
                report.mainThreadP95Ms = Percentile(mainThread, 95);
            }
            string path = Path.Combine(Application.persistentDataPath, "FrameWorkBenchmark-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            Debug.Log("FrameWork benchmark (-1 = unavailable) " + path);
        }

        void OnDisable()
        {
            cpu.Dispose();
            memory.Dispose();
            gc.Dispose();
        }
#endif
    }
}
