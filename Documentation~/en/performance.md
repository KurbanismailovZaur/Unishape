# Performance and tests

## How to measure a frame

Start with a scene that resembles your project. Keep the camera, resolution, quality level and lighting fixed. Profile a Player build after shaders and caches have warmed up. Measure the main thread, render thread and GPU separately. Opening the Profiler can change the timing, especially in the Editor.

## Lower the cost of updates

- For a persistent component, change related properties inside one `BeginUpdate()` scope. Use `Size` when both dimensions change.
- Keep nearby draws with the same mesh, blend mode, depth state and texture together when the visual order allows it. Check the result in Frame Debugger.
- Reuse paths across frames. Move the object or set `Draw.Matrix` for motion. Changing path points triggers CPU work.
- Check overdraw on the target device. A handful of large translucent contours can cover more pixels than a dense row of icons.

## Test the package

In your project's `Packages/manifest.json`, include `com.codomaster.unishape` in the `testables` array. Keep other packages already listed there. Open Unity Test Runner and run `Unishape.Tests` in Edit Mode and `Unishape.PlayTests` in Play Mode. Configure the render pipeline before running pixel tests.

On Unity 6000.7.0f1 each pipeline passed 44 Edit Mode tests and 16 Play Mode tests. The allocation test first detects deliberate allocations. It then verifies zero recorded main-thread GC allocation events during warmed component edits, command submission and path reuse. This check covers the measured code section only.

## Unishape 1.0.0 in a standalone Player

The table shows milliseconds from the start of the update to the return of `Camera.Render()`. This interval includes camera work. 95% of the samples took at most the reported p95 time. A blocking one-pixel readback followed each render. The CSV column `readback_ms` includes that wait. Profile the GPU separately for GPU execution times.

Unity 6000.7.0f1 on Windows x64 with Mono, Direct3D 11 and linear color. AMD Ryzen Threadripper 3990X and GeForce RTX 3080. A single orthographic camera rendered into a 1280 × 720 texture with VSync disabled.

Each pipeline ran in three separate processes, one at a time. Each process cycled through the seven workloads four times, skipping 60 warm-up frames and recording the next 180 for each workload. The table pools 2,160 samples per workload and pipeline. Settings and hardware affect the results.

| Workload | URP median | URP p95 | HDRP median | HDRP p95 |
| --- | --- | --- | --- | --- |
| 192 panels, color | 0.494 | 0.702 | 1.995 | 2.862 |
| 192 panels, size, border and color | 0.664 | 0.926 | 2.195 | 3.079 |
| 256 discs | 0.350 | 0.573 | 1.624 | 2.676 |
| 256 lines | 0.365 | 0.560 | 1.627 | 2.467 |
| 256 mixed primitives | 0.355 | 0.556 | 1.601 | 2.449 |
| 48 filled and outlined paths | 0.522 | 0.812 | 1.830 | 2.647 |
| 256 spheres | 0.318 | 0.517 | 1.559 | 2.534 |

![Median and 95th percentile of the update and render interval in Unity](../images/Benchmark.png)

[Benchmark component, instructions and raw measurements](../../Benchmarks~/README.md)

---

[Contents](README.md) · [Русский](../ru/performance.md) · [Notion](https://mashabela.notion.site/43eb35befbee81dfa923e8fbc0c1d4fb) · [Next → Troubleshooting and limits](troubleshooting.md)
