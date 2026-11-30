# Issue #246 Performance Benchmark

Open `InstantiateBenchmark.unity` and enter Play Mode to run the benchmark automatically and print the results to the Console. Change the item count and repetition count in the `Benchmark` component's Inspector. Enable `Add SoftMaskable Automatically` in the SoftMask settings before running.

`Item.prefab` has up to five hierarchy levels and contains nine `Image` components per instance. The benchmark compares four cases using the same prefab: unmasked, SoftMask enabled, SoftMask disabled only during creation, and both SoftMask and the `SoftMaskable` on the same root object disabled during creation.

Each case performs one warm-up run followed by three measured runs. The benchmark reports the median for creation, re-enabling, Canvas update, and total time. Since each median is calculated independently, the medians of the separate phases do not necessarily add up to the median total time. Canvas update time includes deferred work and UI updates triggered by `Canvas.ForceUpdateCanvases()`. It excludes child destruction and GPU rendering time.

The Profiler markers are `Issue246.Instantiate`, `Issue246.EnableSoftMask`, and `Issue246.RebuildCanvases`.

## Example Measurements

Measured in the Unity 6000.0.71f1 Editor on macOS 15.8.3 with an Apple M1 Max. Values are in milliseconds and show the median for the SoftMask-enabled case. The same benchmark, including Canvas updates, was run before and after the Issue #246 fix. Editor results vary by device and project configuration.

| Items | Creation before fix | Creation after fix | Total before fix | Total after fix |
|---:|---:|---:|---:|---:|
| 70 | 28.614 | 17.272 | 48.568 | 45.396 |
| 140 | 60.963 | 32.473 | 100.334 | 87.105 |
| 280 | 145.369 | 67.257 | 224.564 | 178.263 |

After the fix, some work moved from creation into the following Canvas update. For 280 items, Canvas update time was 79.194 ms before the fix and 111.592 ms after it.

The case that disables only SoftMask during creation starts from a state where SoftMask was enabled once during the warm-up. The root still has its `SoftMaskable` component.

## Notes

Before the fix, each direct-child addition caused the `SoftMask` and the `SoftMaskable` on the same GameObject to scan existing direct children from the beginning. Adding N children sequentially to the same parent therefore caused a quadratic increase in child checks. The `SoftMaskable` added to each new child also checked that child's hierarchy in `OnEnable`, so the component-addition cost depended on the prefab's hierarchy and item count.

In a separate Profiler capture of a frame that added 280 items, `Issue246.Instantiate` took 151.008 ms. The SoftMask and SoftMaskable hierarchy-change callbacks ran 280 times each and took 56.914 ms and 23.707 ms, respectively. These timings include the called functions; nested Profiler markers must not be added together.

After the fix, hierarchy-change notifications are processed together before the next Canvas update. If a component is needed immediately, add `SoftMaskable` explicitly. Disabling components temporarily is only a way to isolate benchmark costs; it is not a generally supported workaround.
