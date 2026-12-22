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

---

[Contents](README.md) · [Русский](../ru/performance.md) · [Notion](https://mashabela.notion.site/43eb35befbee81dfa923e8fbc0c1d4fb) · [Next → Troubleshooting and limits](troubleshooting.md)
