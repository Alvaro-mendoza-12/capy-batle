using System;
using System.Globalization;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    public struct NativeDeviceTelemetry
    {
        public bool IsNativeAndroid;
        public int BatteryPercent;
        public bool IsCharging;
        public float BatteryTempCelsius;
        public string ThermalStatus;
        public long AvailableRamMb;
        public long TotalRamMb;
        public int AndroidSdkInt;
        public string PrimaryAbi;
    }

    /// <summary>
    /// Lightweight runtime performance & native device diagnostics sampler for real-device human QA:
    /// Startup load time, FPS avg/min, frame time avg/p95, hitch counter (>33ms), managed heap & peak MB,
    /// GC Gen0/Gen1 collections, touch responsiveness counter, runtime error/exception counter,
    /// and live Android Battery / Thermal / RAM sensors via CapyDeviceDiagnosticsBridge.
    /// Zero heap allocations per frame.
    /// </summary>
    public sealed class RuntimePerformanceProfiler : MonoBehaviour
    {
        private const int SampleWindow = 120;
        private readonly float[] _frameTimesMs = new float[SampleWindow];
        private int _sampleCursor;
        private int _samplesCollected;
        private int _initialGcGen0;
        private int _initialGcGen1;
        private float _sessionStartTime;
        private float _peakHeapMb;
        private int _hitchFramesOver33Ms;
        private int _runtimeErrorCount;
        private string _lastRuntimeError = "";
        private int _touchEventsObserved;

        public float StartupLoadSeconds { get; private set; }
        public float SessionSeconds => Mathf.Max(0f, Time.realtimeSinceStartup - _sessionStartTime);
        public float AverageFps { get; private set; } = 60f;
        public float MinFps { get; private set; } = 60f;
        public float AverageFrameTimeMs { get; private set; } = 16.6f;
        public float P95FrameTimeMs { get; private set; } = 16.6f;
        public int HitchFramesOver33Ms => _hitchFramesOver33Ms;
        public float ManagedHeapMb => GC.GetTotalMemory(false) / (1024f * 1024f);
        public float PeakManagedHeapMb => _peakHeapMb;
        public int GcGen0Delta => Math.Max(0, GC.CollectionCount(0) - _initialGcGen0);
        public int GcGen1Delta => Math.Max(0, GC.CollectionCount(1) - _initialGcGen1);
        public int RuntimeErrorCount => _runtimeErrorCount;
        public string LastRuntimeError => _lastRuntimeError;
        public int TouchEventsObserved => _touchEventsObserved;

        private void Awake()
        {
            _sessionStartTime = Time.realtimeSinceStartup;
            _initialGcGen0 = GC.CollectionCount(0);
            _initialGcGen1 = GC.CollectionCount(1);
            _peakHeapMb = ManagedHeapMb;
            Application.logMessageReceived += HandleUnityLog;
        }

        private void Start()
        {
            StartupLoadSeconds = Mathf.Max(0.01f, Time.realtimeSinceStartup);
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleUnityLog;
        }

        private void HandleUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _runtimeErrorCount++;
                _lastRuntimeError = string.IsNullOrEmpty(condition)
                    ? type.ToString()
                    : (condition.Length > 96 ? condition.Substring(0, 96) + "…" : condition);
            }
        }

        private void Update()
        {
            float dtMs = Mathf.Clamp(Time.unscaledDeltaTime * 1000f, 1f, 250f);
            _frameTimesMs[_sampleCursor] = dtMs;
            _sampleCursor = (_sampleCursor + 1) % SampleWindow;
            if (_samplesCollected < SampleWindow) _samplesCollected++;
            if (dtMs > 33.4f) _hitchFramesOver33Ms++;

            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                    if (Input.GetTouch(i).phase == TouchPhase.Began) _touchEventsObserved++;
            }
            else if (Input.GetMouseButtonDown(0))
            {
                _touchEventsObserved++;
            }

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
            MinFps = max1 > 0.1f ? 1000f / max1 : 60f;
            P95FrameTimeMs = count >= 20 ? max3 : max1;
            float heap = ManagedHeapMb;
            if (heap > _peakHeapMb) _peakHeapMb = heap;
        }

        public NativeDeviceTelemetry SampleNativeDeviceTelemetry()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass("com.novvin.capybattle.CapyDeviceDiagnosticsBridge"))
                {
                    string raw = bridge.CallStatic<string>("sampleDiagnostics", activity);
                    return ParseNativeTelemetryPayload(raw, isNativeAndroid: true);
                }
            }
            catch
            {
                return new NativeDeviceTelemetry
                {
                    IsNativeAndroid = true,
                    BatteryPercent = Mathf.RoundToInt(SystemInfo.batteryLevel * 100f),
                    IsCharging = SystemInfo.batteryStatus == BatteryStatus.Charging || SystemInfo.batteryStatus == BatteryStatus.Full,
                    BatteryTempCelsius = -1f,
                    ThermalStatus = "JNI_UNAVAILABLE",
                    AvailableRamMb = -1,
                    TotalRamMb = SystemInfo.systemMemorySize,
                    AndroidSdkInt = 0,
                    PrimaryAbi = "android"
                };
            }
#else
            return new NativeDeviceTelemetry
            {
                IsNativeAndroid = false,
                BatteryPercent = SystemInfo.batteryLevel >= 0f ? Mathf.RoundToInt(SystemInfo.batteryLevel * 100f) : -1,
                IsCharging = SystemInfo.batteryStatus == BatteryStatus.Charging || SystemInfo.batteryStatus == BatteryStatus.Full,
                BatteryTempCelsius = -1f,
                ThermalStatus = "N/A_DESKTOP",
                AvailableRamMb = -1,
                TotalRamMb = SystemInfo.systemMemorySize,
                AndroidSdkInt = 0,
                PrimaryAbi = Application.platform.ToString()
            };
#endif
        }

        public static NativeDeviceTelemetry ParseNativeTelemetryPayload(string raw, bool isNativeAndroid)
        {
            var data = new NativeDeviceTelemetry
            {
                IsNativeAndroid = isNativeAndroid,
                BatteryPercent = -1,
                BatteryTempCelsius = -1f,
                ThermalStatus = "UNKNOWN",
                AvailableRamMb = -1,
                TotalRamMb = -1,
                PrimaryAbi = "unknown"
            };
            if (string.IsNullOrWhiteSpace(raw)) return data;
            string[] parts = raw.Split('|');
            if (parts.Length >= 1) int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.BatteryPercent);
            if (parts.Length >= 2) bool.TryParse(parts[1], out data.IsCharging);
            if (parts.Length >= 3) float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out data.BatteryTempCelsius);
            if (parts.Length >= 4 && !string.IsNullOrEmpty(parts[3])) data.ThermalStatus = parts[3];
            if (parts.Length >= 5) long.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.AvailableRamMb);
            if (parts.Length >= 6) long.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.TotalRamMb);
            if (parts.Length >= 7) int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.AndroidSdkInt);
            if (parts.Length >= 8 && !string.IsNullOrEmpty(parts[7])) data.PrimaryAbi = parts[7];
            return data;
        }

        public string BuildDiagnosticsLine()
        {
            RecomputeMetrics();
            var hw = SampleNativeDeviceTelemetry();
            string bat = hw.BatteryPercent >= 0 ? $"{hw.BatteryPercent}%{(hw.IsCharging ? "⚡" : "")}" : "N/A";
            string temp = hw.BatteryTempCelsius > 0f ? $"{hw.BatteryTempCelsius:0.0}°C" : "N/A";
            string ram = hw.AvailableRamMb > 0 && hw.TotalRamMb > 0 ? $"{hw.AvailableRamMb}/{hw.TotalRamMb}MB libres" : $"{SystemInfo.systemMemorySize}MB sist.";
            return $"[Perf QA] Arranque={StartupLoadSeconds:0.00}s · FPS={AverageFps:0.0} (min {MinFps:0.0}) · Avg={AverageFrameTimeMs:0.0}ms · p95={P95FrameTimeMs:0.0}ms · Hitches(>33ms)={_hitchFramesOver33Ms} · " +
                   $"Heap={ManagedHeapMb:0.0}MB (pico {_peakHeapMb:0.0}MB) · GC0={GcGen0Delta}/GC1={GcGen1Delta} · Errores={_runtimeErrorCount} · Toques={_touchEventsObserved} · Sesión={SessionSeconds:0.0}s\n" +
                   $"[Sensores HW] Bat={bat} · Temp={temp} · Térmica={hw.ThermalStatus} · RAM={ram} · ABI={hw.PrimaryAbi}";
        }
    }
}
