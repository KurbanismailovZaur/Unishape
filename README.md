# Unishape

[**Documentation in Notion**](https://mashabela.notion.site/Unishape-43eb35befbee80aeb2a8cba57f03f738) · [English](https://mashabela.notion.site/Unishape-English-43eb35befbee81d88e99d9e93e4fb3f0) · [Русский](https://mashabela.notion.site/Unishape-43eb35befbee813b96f1d2a0c821a681) · [OpenUPM](https://openupm.com/packages/com.codomaster.unishape/)

![Unishape 1.0.0 rendered in Unity](Documentation~/images/Cover.png)

Draw a progress ring, a map marker or an entire overlay in world space with one script. Edit persistent figures in Scene View or record commands for a specific camera. Unishape targets **Unity 6.7** (`6000.7.0f1`) and later with URP or HDRP 17.7+.

- 16 parametric symbols, 11 kinds of 3D primitive, lines, circles, arcs, pies, rectangles, triangles, quads and reusable paths.
- Gradients, outlines, dashes, stencils, nine blend modes, textures and optional TextMesh Pro labels.
- Shared geometry and materials, ordered instanced commands and scoped edits with `BeginUpdate()`.

## Install

```bash
openupm add com.codomaster.unishape
```

For a Git installation, use this URL in Unity Package Manager.

```text
https://github.com/KurbanismailovZaur/Unishape.git#v1.0.0
```

**URP** · Select your camera's Renderer Data and run **Tools → Unishape → Add to selected URP renderer**. Keep Render Graph enabled. Repeat for other active renderers.

**HDRP** · Enable **Custom Pass** in HDRP and the camera's Frame Settings. Unishape registers the camera passes automatically.

Import **Vector Gallery** from Package Manager → Samples. Add `VectorGallery` at the origin and use an orthographic camera at `(0, 0, -10)` with zero rotation, size 4.5 and a landscape aspect ratio. If your scripts use assembly definitions, reference `Unishape`.

## Draw a progress indicator

Save the following script as `ProgressDial.cs`, attach it to an empty object, and adjust **Progress** in the Inspector.

```csharp
using UnityEngine;
using Unishape;

[ExecuteAlways]
public sealed class ProgressDial : ShapeDrawer
{
    [Range(0, 1)] public float Progress = 0.72f;

    public override void DrawFrame(Camera camera)
    {
        using (Draw.Command(camera))
        {
            Draw.Matrix = transform.localToWorldMatrix;
            Draw.Ring(Vector3.zero, 1, 0.14f, Color.gray);
            float top = Mathf.PI * 0.5f;
            float sweep = Mathf.PI * 2 * Progress;
            Draw.Arc(Vector3.zero, 1, 0.14f,
                top - sweep, top, ArcEndCap.Round, Color.cyan);
            Draw.Star(Vector3.zero, 0.58f, 5, 0.5f, Color.yellow);
        }
    }
}
```

![Sixteen symbols drawn with Draw.Icon](Documentation~/images/Symbols.png)

## Tests

Use Unity Test Runner to run `Unishape.Tests` in Edit Mode and `Unishape.PlayTests` in Play Mode. Each pipeline passed 44 Edit Mode tests and 16 Play Mode tests in Unity 6000.7.0f1. See [profiling and tests](Documentation~/en/performance.md) or the [Notion guide](https://mashabela.notion.site/Performance-and-tests-43eb35befbee81dfa923e8fbc0c1d4fb).

[Standalone benchmark and raw data](Benchmarks~/README.md) · [Результаты измерений](Documentation~/ru/performance.md)

## Guides

- [English guide](Documentation~/en/README.md) · [Руководство на русском](Documentation~/ru/README.md)
- [Установка и первый кадр](Documentation~/ru/install.md) · [Диагностика и ограничения](Documentation~/ru/troubleshooting.md)
- [Changelog](CHANGELOG.md) · [MIT license](LICENSE.md)
