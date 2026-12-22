# Depth, masks, images and text

A marker on the ground should disappear behind a wall. A selection outline may need to stay visible. Choose a camera stage and a depth comparison before drawing either effect.

## Camera stages

| Stage | URP | HDRP |
| --- | --- | --- |
| `BeforeTransparents` | After skybox | Before transparent objects |
| `AfterTransparents` | After transparent objects | Before post-processing |

The default `CompareFunction.LessEqual` respects scene depth. `Always` is useful for an overlay in the world camera. A screen-space overlay Canvas still draws over the result. For UI clipping or sorting, render into a texture and present it with a `RawImage`.

## Blend modes

`Transparent` uses source alpha and soft contour coverage. `Opaque` clips the contour and writes depth. `Additive` works well for glows. `Multiply` and `Screen` darken or brighten the result. Other options include `Premultiplied` and `Subtract`. For positive alpha, `Darken` takes the minimum of the background and `lerp(1, RGB, alpha)`. `Lighten` takes the maximum of the background and `RGB * alpha`. With HDR shape colors the threshold can exceed 1. In `Darken`, zero alpha preserves the background, but any positive alpha with a standard 0–1 color can clamp HDR highlights to 1. To fade a bright HDR background smoothly, use `Multiply` with black and animate its alpha.

## Crop an image to a disc

Pass a `Texture` named `texture` to this example. The transparent disc writes stencil ID `1`. Only its covered pixels accept the image. A depth-stencil target is required.

```csharp
using (Draw.Command(camera))
{
    Draw.SetStencil(1, UnityEngine.Rendering.CompareFunction.Always,
        UnityEngine.Rendering.StencilOp.Replace);
    Draw.Disc(Vector3.zero, 1, Color.clear);
    Draw.SetStencil(1, UnityEngine.Rendering.CompareFunction.Equal);
    Draw.Image(texture, Vector3.zero, Vector2.one * 2, Color.white);
}
```

The two stencil bits reserved for users in HDRP accept IDs `0–3`. Unishape maps those IDs to bits 6 and 7. URP uses its low four bits for IDs `0–15`. Use a unique nonzero ID for the mask and coordinate its use with other effects. The stencil value remains until it is overwritten or the buffer is cleared.

## TextMesh Pro

Install Unity UI with TextMesh Pro and import the TMP essential resources. Save `MarkerText.cs` and assign a `TMP_FontAsset` in the Inspector. The example creates the label once and faces it toward the camera.

```csharp
using UnityEngine;
using TMPro;
using Unishape;

public sealed class MarkerText : ShapeDrawer
{
    public TMP_FontAsset Font;
    private Label _label;

    public override void OnEnable()
    {
        if (Font) _label = new Label(Font, "A1", 0.4f);
        base.OnEnable();
    }

    public override void DrawFrame(Camera camera)
    {
        if (_label == null) return;
        using (Draw.Command(camera))
            _label.DrawAt(transform.position, camera.transform.rotation);
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _label?.Dispose();
        _label = null;
    }
}
```

Change `Value`, `Size` or `Color` before the first draw of the label. Give simultaneous labels separate instances. `Label` submits the TMP mesh and material. Keep it alive until the camera finishes rendering and dispose it when the owner is disabled.

`Draw.Image` samples the whole texture. `Draw.CustomMesh(mesh, material, matrix)` uses pass zero of the supplied material. Its shader controls blending and depth. The caller owns both resources.

---

[Contents](README.md) · [Русский](../ru/layers.md) · [Notion](https://mashabela.notion.site/43eb35befbee81cabd99e080ffd6f96e) · [Next → Performance and tests](performance.md)
