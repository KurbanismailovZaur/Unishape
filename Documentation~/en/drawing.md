# Drawing from a script

Use `ShapeDrawer` when a whole effect should belong to one GameObject. A single object can draw a dial, its background and a marker. Change one value to update the result in Scene View or during play.

## A progress dial

Save the script as `ProgressDial.cs`. Attach it to an object at the origin. Use the camera from the setup guide. The cyan arc grows clockwise from twelve o’clock. At `0` it disappears. At `1` it becomes a complete ring.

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

## When to record commands

- Unity calls `DrawFrame` once for each eligible camera that begins rendering. Filter the camera before opening the command when the effect belongs to a single view.
- `RespectCullingMask` is on by default. The camera must include the drawer’s layer. Preview and reflection cameras are skipped.
- `Draw.Command(camera)` records one submission for that camera in the current frame. The default stage is `AfterTransparents`. Record again for the next frame. The main thread owns the queue.
- If you override `OnEnable` or `OnDisable`, call the corresponding base method. It adds or removes the camera callback.

## Work in local coordinates

The first disc below uses a translated matrix. Closing `MatrixScope` restores the original matrix for the second disc. This also works when an exception interrupts the block.

```csharp
using (Draw.Command(camera, DrawStage.BeforeTransparents))
{
    Draw.Matrix = transform.localToWorldMatrix;
    using (Draw.MatrixScope)
    {
        Draw.Matrix *= Matrix4x4.Translate(Vector3.right);
        Draw.Disc(Vector3.zero, 0.25f, Color.cyan);
    }
    Draw.Disc(Vector3.zero, 0.25f, Color.yellow);
}
```

A nested command inherits the current style. Leaving it restores the outer camera, matrix, color multiplier and drawing settings. `Draw.Push()` and `Draw.Pop()` save and restore the whole style within one command. `Draw.ResetAllDrawStates()` returns to the defaults, including an identity matrix.

Commands execute in submission order within a stage. To draw a frame around a translucent fill, submit the fill first. A different material, texture or mesh starts a new batch.

---

[Contents](README.md) · [Русский](../ru/drawing.md) · [Notion](https://mashabela.notion.site/43eb35befbee81ceb644f4f680f7d327) · [Next → Components and the Inspector](components.md)
