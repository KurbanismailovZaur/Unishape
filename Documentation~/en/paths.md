# Lines, arcs and paths

A short line needs two endpoints. A reusable route needs a path that survives between frames. The choice affects the cost of updating it.

![Line caps, dashes, an arc, sectors and a Bézier curve in Unity](../images/Strokes.png)

## Lines and circular strokes

`Draw.LineGeometry` selects `Flat2D` for local XY, `Billboard` for camera-facing segments and `Volumetric3D` for a cylinder. Use `LineEndCap.None` for a flush cut, `Square` to extend a flat line by half its width, and `Round` for rounded ends.

`Draw.Pie` fills the space between the center and the rim. `Draw.Arc` draws a stroke between two angles in radians. Angles start on positive X and increase toward positive Y. Use the actual interval you want, for example `350°` to `370°` converted with `Mathf.Deg2Rad` to cross the seam.

```csharp
Draw.UseDashes = true;
Draw.DashStyle = new DashStyle(0.35f, 0.15f, 0, DashType.Round);
Draw.Ring(Vector3.zero, 1.2f, 0.12f, Color.cyan);
Draw.UseDashes = false;
Draw.LineEndCaps = LineEndCap.Round;
Draw.Line(Vector3.left, Vector3.right, 0.08f, Color.white);
```

`DashStyle` takes length, gap, offset and cap style. Closed rings adjust the pitch to a whole number of dashes. Dashes apply to flat and camera-facing segments, polylines, rings and arcs. A gap of zero makes a ring continuous.

## Units

`Draw.ThicknessSpace` defaults to `Meters` in local units. Choose `Pixels` for a width in camera pixels or `ShortSidePercent` for a percentage of the shorter viewport dimension. For example, `1` means eight pixels in an 800 × 1200 viewport. Use a uniform scale for screen widths. Perspective conversion uses depth at the stroke's reference point.

## A reusable Bézier path

Attach `TrailExample.cs` to an empty object. The first point and the two control points define a cubic segment sampled into 48 pieces.

```csharp
using UnityEngine;
using Unishape;

public sealed class TrailExample : ShapeDrawer
{
    private PolylinePath _path;

    public override void OnEnable()
    {
        _path = new PolylinePath();
        _path.AddPoint(new Vector3(-2, 0));
        _path.BezierTo(new Vector3(-1, 2), new Vector3(1, -2),
            new Vector3(2, 0), 48);
        base.OnEnable();
    }

    public override void DrawFrame(Camera camera)
    {
        using (Draw.Command(camera))
        {
            Draw.Matrix = transform.localToWorldMatrix;
            Draw.PolylineGeometry = PolylineGeometry.Flat2D;
            Draw.PolylineJoins = PolylineJoins.Round;
            Draw.Polyline(_path, false, 0.1f, Color.cyan);
        }
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _path?.Dispose();
    }
}
```

`Flat2D` caches the mesh until its points, closure or join type change. Set `PolylineJoins` to `Miter`, `Bevel` or `Round`. Billboard and dashed paths submit individual segments. For a short curve you can also call `Draw.Bezier` directly.

## A concave polygon

Use the following code inside a command. The path can be disposed before the camera renders. Unishape keeps the referenced mesh alive through the pass.

```csharp
using var face = new PolygonPath();
face.AddPoint(new Vector3(-1, -1));
face.AddPoint(new Vector3(1, -1));
face.AddPoint(new Vector3(0, 0));
face.AddPoint(new Vector3(1, 1));
face.AddPoint(new Vector3(-1, 1));
Draw.Polygon(face, PolygonTriangulation.EarClipping, Color.cyan);
```

Use `Convex` only for convex contours. `EarClipping` accepts a simple concave outline in local XY. Supply points in perimeter order without holes or crossings. To animate just the color, width or position, keep the same points and change the draw arguments.

---

[Contents](README.md) · [Русский](../ru/paths.md) · [Notion](https://mashabela.notion.site/43eb35befbee81d89423fd097f498825) · [Next → 3D primitives](solids.md)
