# 3D primitives

Use `SolidShape` for an object in the hierarchy. Use `Draw.Shape3D` for a temporary marker, a preview or a large group of repeated objects. Both paths use the same mesh cache.

![Eleven 3D primitives in Unity. The last cell shows a second prism with three sides.](../images/Solids.png)

## A prism and a torus

Place these calls in a command block. Both objects use depth writes. Rotate the camera to see the back parts of the torus disappear behind the front.

```csharp
Draw.BlendMode = Unishape.BlendMode.Opaque;
var pose = Quaternion.Euler(-28, -32, 0);
Draw.Shape3D(Solid.Prism, new Vector3(-1.3f, 0), pose,
    new Vector3(1.5f, 1.8f, 1.5f), Color.cyan, detail: 6);
Draw.Torus(new Vector3(1.3f, 0), Quaternion.Euler(-50, 0, 0),
    1, Color.yellow, detail: 40);
```

## Dimensions and detail

- `Cuboid` uses the three edge lengths. `Pyramid` has a square base. `Octahedron` has eight faces.
- `Sphere` and `Ellipsoid` share a mesh. Set different dimensions for the ellipsoid. `Capsule` has its long axis along local Y. For round ends, start with a height twice its diameter.
- `Cylinder`, `Cone`, `Frustum` and `Prism` stand on the local Y axis. The top radius of a frustum is half the bottom radius. Set `detail` to three for a triangular prism or six for a hexagonal one.
- `Torus` uses the outside diameter in X and Z. With uniform scale the tube diameter is one quarter of the outer diameter. `Draw.Torus` accepts the outside radius.

`detail` ranges from `3` to `96`. Fixed-face solids ignore it. Keep a small set of values because each distinct shape and detail pair can need a separate mesh. The generated mesh is uploaded once and its CPU copy is released.

## Lighting and depth

`lighting` blends between flat color at `0` and a fixed directional highlight at `1`. The highlight is computed from vertex normals and ignores scene lights. For a scene-lit surface submit a mesh and its own material with `Draw.CustomMesh`. Use positive sizes. The solid variant culls back faces.

For solid objects choose `BlendMode.Opaque` so nearer surfaces can hide farther ones. Transparent objects preserve submission order. Draw them back to front if they overlap.

---

[Contents](README.md) · [Русский](../ru/solids.md) · [Notion](https://mashabela.notion.site/43eb35befbee81d9a38aef7018d13d35) · [Next → Depth, masks, images and text](layers.md)
