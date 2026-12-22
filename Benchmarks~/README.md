# Unishape benchmark

This directory contains a standalone Unity workload and the measurements behind the [English](../Documentation~/en/performance.md) and [Russian](../Documentation~/ru/performance.md) guides. The test scripts stay outside Unity's compilation until you copy the component into a test project.

![Measured update and render interval](../Documentation~/images/Benchmark.png)

## Run in a Player

1. Create a dedicated URP or HDRP project. Use Unity 6000.7.0f1 with render pipeline 17.7.0 for the configuration recorded here. Install Unishape and [configure the renderer](../Documentation~/en/install.md). Make sure the Image Conversion module is enabled.
2. Copy [UnishapeBenchmark.cs](UnishapeBenchmark.cs) to `Assets`. Create an empty scene with one empty GameObject at the origin. Attach `UnishapeBenchmark`. It creates its own camera, geometry and render target. Save this scene and use it as the only scene in the build.
3. Build a non-development Windows x64 Player with Mono and linear color. Use a fresh directory for each run. Keep the Unity log outside that directory. Run one Player at a time and wait for it to exit.

```powershell
Start-Process -FilePath .\Example.exe -Wait -WindowStyle Hidden -ArgumentList '-batchmode -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 --output=C:/Temp/URP1'
```

Each process cycles through the seven workloads four times. Each visit takes 60 warm-up frames and 180 measured frames. Inspect the seven PNG files and `pixels.csv` in the output directory. A missing capture, a nearly blank target or an incomplete series fails validation. Three launches provide 2,160 samples per workload. For the archived results, launches alternated between pipelines, reversing their order on the second pair.

## Recalculate the results

Use Python 3.10 or later from this directory. The scripts use the standard library. The first command computes a new summary and saves a copy of the input tables. Choose a new destination for each archive. The remaining commands verify the included [URP](URP/summary.json) and [HDRP](HDRP/summary.json) archives and run the validation tests.

```bash
python -B summarize.py C:/Temp/URP1 C:/Temp/URP2 C:/Temp/URP3 --archive C:/Temp/URP-report
python -B summarize.py URP --verify
python -B summarize.py HDRP --verify
python -B -m unittest -v
```

## Workloads

| Case | Work per frame |
| --- | --- |
| Color | Change the color of 192 rounded panels. |
| Resize | Change size, border width and color on the same panels inside one `BeginUpdate()` per panel. |
| Discs | Draw 256 discs with varying radius and color. |
| Lines | Draw 256 lines with rounded ends. |
| Mixed | Alternate rings, discs, rounded rectangles, lines and arcs over 256 commands. |
| Paths | Draw 48 rotated instances of a 48-point polygon, each with a closed polyline and round joins. The two paths are reused. |
| Spheres | Draw 256 spheres with the detail parameter set to 24. |

## Read the CSV

All three intervals share the same starting timestamp. Each includes the work of the preceding interval. **Do not add them together.**

- `update_ms` ends after editing the components or closing the drawing scope.
- `render_ms` ends when `Camera.Render()` returns. It includes the camera and pipeline work on this machine.
- `readback_ms` ends after reading one pixel synchronously from the render target. This wait limits overlap between consecutive frames. Use the GPU Profiler to measure GPU execution directly.

The chart uses the median and the nearest-rank 95th percentile of `render_ms`, pooled across all launches. The archive keeps each sample, the visible pixel counts and machine information. The target is 1280 × 720, with one orthographic camera and VSync disabled. These measurements describe this Player, graphics configuration and hardware. Measure your own scene on its intended device before setting a frame budget.
