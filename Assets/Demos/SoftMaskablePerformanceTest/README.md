# SoftMaskable Performance Test

Open `SoftMaskablePerformanceTest.unity` and enter Play Mode. The benchmark creates 608 empty containers with only a `RectTransform` under the `SoftMask`, then compares Canvas update time and managed GC allocations before and after adding them.

The measurement reuses a `Stopwatch` and reports the median and 95th percentile for `Canvas.ForceUpdateCanvases()` execution time. On Unity 2021.2 and newer it also measures managed allocations with `GC.GetAllocatedBytesForCurrentThread()`. Older Unity versions still run the timing benchmark and explicitly report that managed GC allocation measurement is unavailable. Use the `SoftMaskablePerformanceTest.CanvasRebuild` Profiler marker to inspect Canvas update processing.

Regression tests are in `Tests/SoftMaskablePerformanceTests.cs`. They verify that 608 empty containers add no Canvas rebuild callbacks and that an `Image` added later is still soft-masked. Run them in `UniversalTestProject` with:

```sh
unity command test run --mode playmode --async-tests true --filter SoftMaskablePerformanceTests --project-path UniversalTestProject
```

## Performance Comparison

Measured in `UniversalTestProject` with Unity 6000.0.71f1. Each value summarizes 120 calls to
`Canvas.ForceUpdateCanvases()` before or after creating 608 empty containers. Time values are in
milliseconds; GC values are managed bytes allocated during the measured call.

| `SoftMaskable` version | Before containers (median / P95) | With 608 containers (median / P95) | Median change | GC allocation (median / P95) |
|---|---:|---:|---:|---:|
| Before `b4b52a0` (`b4b52a0^`) | 0.094 / 0.122 | 0.546 / 0.698 | +0.452 ms | 0 / 0 B |
| `b4b52a0`, run 1 | 0.100 / 0.128 | 0.103 / 0.123 | +0.003 ms | 0 / 0 B |
| `b4b52a0`, run 2 | 0.095 / 0.114 | 0.080 / 0.101 | -0.015 ms | 0 / 0 B |

With the pre-commit implementation, 608 graphic-less `SoftMaskable` components added 0.452 ms
to the measured Canvas update in this run. With `b4b52a0`, the observed update time with the
containers was 0.080–0.103 ms, 81–85% lower than the pre-commit result. The small before/after
difference in the fixed version is within measurement noise. No managed allocations were observed
inside the measured Canvas update call in either version.

These are Editor measurements and can vary with machine load and project configuration.
