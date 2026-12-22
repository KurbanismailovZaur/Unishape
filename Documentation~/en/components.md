# Components and the Inspector

A component is useful when a designer wants to move, size or animate an individual object. Start with **GameObject → Unishape**. The parent transform sets the local axes.

## Find the right component

- **Rectangle** supports sharp or rounded corners, fill or border, and a center or lower-left pivot.
- **Disc** switches between Disc, Ring, Pie and Arc. Use **Start** and **End** in radians. A stroke follows a circle centered on the given radius.
- **Line** stores two endpoints in local XY. **Triangle** stores three local vertices and supports a separate color at each corner.
- **Symbol** adds `IconShape`. Pick a silhouette, size, point count or ratio. A positive **Stroke** draws an outline.
- **3D primitive** adds `SolidShape`. Choose a mesh, its dimensions, level of detail and lighting.
- **Quad**, **Path** and **Image** submit commands through `ShapeDrawer`. They need a working camera pass.

Drag the dots in Scene View to adjust a disc’s radius or edit points on a line, triangle or path. The Inspector supports multi-object editing. A `MeshRenderer` component controls sorting and culling for persistent components. The package supplies its mesh and material when it becomes active.

## Change several properties together

Save this as `Pulse.cs` and attach it to a new GameObject. The frame gets bigger and thicker as the color changes.

```csharp
using UnityEngine;
using Unishape;

[RequireComponent(typeof(Unishape.Rectangle))]
public sealed class Pulse : MonoBehaviour
{
    private Unishape.Rectangle _box;

    private void Awake()
    {
        _box = GetComponent<Unishape.Rectangle>();
        _box.Type = Unishape.Rectangle.RectangleType.RoundedBorder;
    }

    private void Update()
    {
        float t = 0.5f + 0.5f * Mathf.Sin(Time.time * 2);
        using (_box.BeginUpdate())
        {
            _box.Size = Vector2.one * (1 + t);
            _box.Thickness = 0.05f + 0.1f * t;
            _box.CornerRadius = 0.2f;
            _box.Color = Color.Lerp(Color.cyan, Color.yellow, t);
        }
    }
}
```

`BeginUpdate()` collects edits until the outermost scope is disposed. A single `Size` assignment changes both dimensions. Set the sorting layer and order through `SortingLayerID` and `SortingOrder`. Avoid accessing `renderer.material` when you want objects to share a material.

## Tint a group

Add `ShapeGroup` to the parent of several `ShapeRenderer` objects. Its **Tint** multiplies all four color channels. Nested groups multiply their tints, and the original colors remain editable. For command-based effects, set `Draw.Tint` in the command scope.

---

[Contents](README.md) · [Русский](../ru/components.md) · [Notion](https://mashabela.notion.site/43eb35befbee81768457cf073cdc4936) · [Next → 2D geometry and gradients](planar.md)
