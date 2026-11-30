using System;
using System.Collections;
using System.Diagnostics;
using Coffee.UISoftMask;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

public class SoftMaskablePerformanceTest : MonoBehaviour
{
    private struct Measurement
    {
        public double medianMilliseconds;
        public double percentile95Milliseconds;
#if UNITY_2021_2_OR_NEWER
        public long medianGcBytes;
        public long percentile95GcBytes;
#endif
    }

    [SerializeField] private SoftMask m_SoftMask;
    [SerializeField] private int m_EmptyContainerCount = 608;
    [SerializeField] private int m_SampleFrames = 120;
    private Measurement _lastMeasurement;

    private IEnumerator Start()
    {
        if (!m_SoftMask || m_EmptyContainerCount < 1 || m_SampleFrames < 1)
        {
            Debug.LogError(
                "[SoftMaskablePerformanceTest] SoftMask, container count, or sample frame count is invalid.");
            yield break;
        }

        var previousSetting = UISoftMaskProjectSettings.addSoftMaskableAutomatically;
        UISoftMaskProjectSettings.addSoftMaskableAutomatically = true;
        try
        {
            yield return RunBenchmark();
        }
        finally
        {
            UISoftMaskProjectSettings.addSoftMaskableAutomatically = previousSetting;
        }
    }

    private IEnumerator RunBenchmark()
    {
        Canvas.ForceUpdateCanvases();
        yield return null;
        yield return MeasureCanvasRebuilds("Before adding containers");
        var baseline = _lastMeasurement;

        var containers = new RectTransform[m_EmptyContainerCount];
        for (var i = 0; i < containers.Length; i++)
        {
            var container = new GameObject($"EmptyContainer{i}", typeof(RectTransform));
            containers[i] = container.GetComponent<RectTransform>();
            containers[i].SetParent(m_SoftMask.transform, false);
        }

        Canvas.ForceUpdateCanvases();
        yield return null;
        Canvas.ForceUpdateCanvases();

        var softMaskableCount = 0;
        foreach (var container in containers)
        {
            if (container.TryGetComponent<SoftMaskable>(out _))
            {
                softMaskableCount++;
            }
        }

        if (softMaskableCount != m_EmptyContainerCount)
        {
            Debug.LogError(
                $"[SoftMaskablePerformanceTest] Expected {m_EmptyContainerCount} empty containers to receive SoftMaskable, but {softMaskableCount} did.");
        }
        else
        {
            Debug.Log(
                $"[SoftMaskablePerformanceTest] SoftMaskable was added to {softMaskableCount} empty containers.");
        }

        yield return MeasureCanvasRebuilds($"After adding {softMaskableCount} empty containers");
        Debug.Log(
            $"[SoftMaskablePerformanceTest] After - before: median Canvas update delta {_lastMeasurement.medianMilliseconds - baseline.medianMilliseconds:+0.000;-0.000;0.000} ms.");
#if UNITY_2021_2_OR_NEWER
        Debug.Log(
            $"[SoftMaskablePerformanceTest] After - before: median managed GC allocation delta {_lastMeasurement.medianGcBytes - baseline.medianGcBytes:+#;-#;0} B.");
#else
        Debug.Log(
            "[SoftMaskablePerformanceTest] Managed GC allocation measurements are available in Unity 2021.2 and newer.");
#endif
    }

    private IEnumerator MeasureCanvasRebuilds(string label)
    {
        var elapsedMilliseconds = new double[m_SampleFrames];
#if UNITY_2021_2_OR_NEWER
        var gcAllocatedBytes = new long[m_SampleFrames];
#endif
        var stopwatch = new Stopwatch();

        yield return null;
        Canvas.ForceUpdateCanvases();
        yield return null;

        for (var i = 0; i < elapsedMilliseconds.Length; i++)
        {
#if UNITY_2021_2_OR_NEWER
            var allocatedBytesBefore = GC.GetAllocatedBytesForCurrentThread();
#endif
            stopwatch.Restart();
            Profiler.BeginSample("SoftMaskablePerformanceTest.CanvasRebuild");
            Canvas.ForceUpdateCanvases();
            Profiler.EndSample();
            stopwatch.Stop();
            elapsedMilliseconds[i] = stopwatch.Elapsed.TotalMilliseconds;
#if UNITY_2021_2_OR_NEWER
            gcAllocatedBytes[i] = GC.GetAllocatedBytesForCurrentThread() - allocatedBytesBefore;
#endif
            yield return null;
        }

        Array.Sort(elapsedMilliseconds);
#if UNITY_2021_2_OR_NEWER
        Array.Sort(gcAllocatedBytes);
#endif
        var percentile95Index = Mathf.CeilToInt(elapsedMilliseconds.Length * 0.95f) - 1;
        var measurement = new Measurement
        {
            medianMilliseconds = Median(elapsedMilliseconds),
            percentile95Milliseconds = elapsedMilliseconds[percentile95Index]
        };
#if UNITY_2021_2_OR_NEWER
        measurement.medianGcBytes = Median(gcAllocatedBytes);
        measurement.percentile95GcBytes = gcAllocatedBytes[percentile95Index];
#endif
        _lastMeasurement = measurement;

        Debug.Log(
            $"[SoftMaskablePerformanceTest] {label}: Canvas update median {_lastMeasurement.medianMilliseconds:F3} ms, 95th percentile {_lastMeasurement.percentile95Milliseconds:F3} ms.");
#if UNITY_2021_2_OR_NEWER
        Debug.Log(
            $"[SoftMaskablePerformanceTest] {label}: managed GC allocation during Canvas update: median {_lastMeasurement.medianGcBytes} B, 95th percentile {_lastMeasurement.percentile95GcBytes} B. Also inspect the SoftMaskablePerformanceTest.CanvasRebuild Profiler marker.");
#else
        Debug.Log(
            $"[SoftMaskablePerformanceTest] {label}: managed GC allocation measurements are available in Unity 2021.2 and newer.");
#endif
    }

    private static double Median(double[] values)
    {
        var middle = values.Length / 2;
        return values.Length % 2 == 0
            ? (values[middle - 1] + values[middle]) / 2
            : values[middle];
    }

    private static long Median(long[] values)
    {
        var middle = values.Length / 2;
        return values.Length % 2 == 0
            ? (values[middle - 1] + values[middle]) / 2
            : values[middle];
    }
}
