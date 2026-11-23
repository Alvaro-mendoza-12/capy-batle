using System;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Lightweight runtime performance diagnostics sampler for real-device human QA
    /// (FPS, average frame time, p95 frame time, managed heap MB, GC collections, session duration).
    /// Zero heap allocations per frame.
    /// </summary>
    public sealed class RuntimePerformanceProfiler : MonoBehaviour
    {
        private const int SampleWindow = 120;
        private readonly float[] _frameTimesMs = new float[SampleWindow];
        private int _sampleCursor;
        private int _samplesCollected;
        private int _initialGcGen0;
        private float _sessionStartTime;
        private float _peakHeapMb;

        public float SessionSeconds => Mathf.Max(0f, Time.realtimeSinceStartup - _sessionStartTime);
        public float AverageFps { get; private set; } = 60f;
        public float AverageFrameTimeMs { get; private set; } = 16.6f;
        public float P95FrameTimeMs { get; private set; } = 16.6f;
        public float ManagedHeapMb => GC.GetTotalMemory(false) / (1024f * 1024f);
        public float PeakManagedHeapMb => _peakHeapMb;
        public int GcGen0Delta => Math.Max(0, GC.CollectionCount(0) - _initialGcGen0);

        private void Awake()
        {
            _sessionStartTime = Time.realtimeSinceStartup;
            _initialGcGen0 = GC.CollectionCount(0);
            _peakHeapMb = ManagedHeapMb;
        }

        private void Update()
        {
            float dtMs = Mathf.Clamp(Time.unscaledDeltaTime * 1000f, 1f, 250f);
            _frameTimesMs[_sampleCursor] = dtMs;
            _sampleCursor = (_sampleCursor + 1) % SampleWindow;
            if (_samplesCollected < SampleWindow) _samplesCollected++;

            if (_sampleCursor == 0 && _samplesCollected > 0)
            {
                RecomputeMetrics();
            }
        }

        public void RecomputeMetrics()
        {
            int count = _samplesCollected;
            if (count <= 0) return;
            float sum = 0f;
            float max1 = 0f, max2 = 0f, max3 = 0f;
            for (int i = 0; i < count; i++)
            {
                float v = _frameTimesMs[i];
                sum += v;
                if (v >= max1) { max3 = max2; max2 = max1; max1 = v; }
                else if (v >= max2) { max3 = max2; max2 = v; }
                else if (v >= max3) { max3 = v; }
            }
            AverageFrameTimeMs = sum / count;
            AverageFps = AverageFrameTimeMs > 0.1f ? 1000f / AverageFrameTimeMs : 60f;
            P95FrameTimeMs = count >= 20 ? max3 : max1;
            float heap = ManagedHeapMb;
            if (heap > _peakHeapMb) _peakHeapMb = heap;
        }

        public string BuildDiagnosticsLine()
        {
            RecomputeMetrics();
            return $"[Perf QA] FPS={AverageFps:0.0} · Avg={AverageFrameTimeMs:0.0}ms · p95={P95FrameTimeMs:0.0}ms · Heap={ManagedHeapMb:0.0}MB (pico {_peakHeapMb:0.0}MB) · GC0={GcGen0Delta} · Sesión={SessionSeconds:0.0}s";
        }
    }
}
