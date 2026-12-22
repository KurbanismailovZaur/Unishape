# 2D geometry and gradients

Most planar figures share a quad. The shader evaluates a contour for each pixel, so a rounded rectangle can sit next to a star in one batch. Use separate objects when you need independent transforms or sorting.

## Sixteen symbols

![The 16 silhouettes accepted by Draw.Icon, rendered in Unity](../images/Symbols.png)

`Draw.Icon(symbol, center, size, paint, points, ratio, stroke)` draws the silhouette in local XY. `size` gives the full bounding box. Some silhouettes leave space inside it. Pass a positive `stroke` for an inside outline.

| Parameter | What it controls |
| --- | --- |
| `points` | Sides of a polygon, tips of a star, petals of a flower or teeth of a gear. The range is 3 to 128. |
| `ratio` | Inner radius of a star, petal depth, gear opening and proportions of selected symbols. The shader clamps it to 0.03–0.97. |
| `size` | Use unequal dimensions for an ellipse, a wide arrow or a capsule. A circle uses equal dimensions. |

## Three figures in a row

Put these calls inside `using (Draw.Command(camera))`. The rectangle has a horizontal gradient, the gear changes color vertically and the heart fades from its center to its edge.

```csharp
Draw.Rectangle(new Vector3(-2, 0), new Vector2(1.7f, 1.2f),
    0.24f, Paint.Horizontal(Color.cyan, Color.blue));
Draw.Icon(Symbol.Gear, Vector3.zero, Vector2.one * 1.8f,
    Paint.Vertical(Color.magenta, Color.white), points: 10, ratio: 0.5f);
Draw.Heart(new Vector3(2, 0), Vector2.one * 1.5f,
    Paint.Radial(Color.white, Color.red));
```

## Geometry and color

- `Draw.Disc` takes a radius. `Draw.Ellipse` takes two radii. `Draw.Rectangle` takes a full size and a corner radius. `Draw.RectangleBorder` adds a thickness measured inward.
- `Draw.Triangle` takes three vertices and optional roundness from `0` to `1`. `Draw.Quad` takes four ordered vertices. Use a simple convex quad to avoid intersecting triangles.
- A `Color` converts to `Paint`. Choose `Horizontal`, `Vertical`, `Radial`, `Angular` or `Corners` for a transition. The four corner colors start at bottom left and follow the outline counterclockwise. For triangles, the first three colors follow the three vertices.
- In a Linear project pass ordinary inspector colors. Unishape converts them for the shader. Passing `color.linear` yourself applies the conversion twice.

For a custom silhouette with a changing number of vertices, use a polygon path. For a regular polygon, prefer `Draw.RegularPolygon`.

---

[Contents](README.md) · [Русский](../ru/planar.md) · [Notion](https://mashabela.notion.site/43eb35befbee814bb3b0cbc150645eb2) · [Next → Lines, arcs and paths](paths.md)
