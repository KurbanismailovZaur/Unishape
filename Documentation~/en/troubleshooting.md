# Troubleshooting and limits

## Find a missing draw

1. Place an orthographic camera at `(0, 0, -10)`, looking along positive Z. Add a disc at the origin. Check the camera layer mask, scale, radius and alpha.
2. Run **Vector Gallery**. If the component is visible but the sample is missing, check the active URP Renderer Feature or HDRP Custom Pass settings for this camera. A quality level can point to another renderer.
3. Check that `DrawFrame` opens a command, that the command belongs to this camera and that `OnEnable` calls the base implementation. A pass that has already been recorded cannot accept more commands.
4. In a Player build, keep GPU instancing variants. Unity’s automatic stripping was tested with the supplied material in `Resources`. Custom shader stripping rules must preserve `Unishape/Vector`.
5. If an opaque object hides a marker, check `Draw.ZTest` and depth writes. If the whole scene is washed out or darker in HDRP, check the exposure and post-processing settings.

## Limits in 1.0

- Flat paths use local XY. Ear clipping accepts a single simple outline without holes.
- Components with `MeshRenderer` and command-based drawers have different sorting rules. A `CanvasGroup` does not fade world geometry.
- Solids use a fixed highlight and positive dimensions. For a custom lighting model, supply a material with `Draw.CustomMesh`.
- The package targets URP and HDRP. Built-in Render Pipeline and XR are outside the verified configurations.

---

[Contents](README.md) · [Русский](../ru/troubleshooting.md) · [Notion](https://mashabela.notion.site/43eb35befbee813fb76ef733f7619113)
