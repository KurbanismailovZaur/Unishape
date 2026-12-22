# Setup and first render

The fastest way to check a new project is to render a ring, a curve and a grid of symbols. The **Vector Gallery** sample draws all three with one camera.

## Install the package

Use **Unity 6.7** (`6000.7.0f1`) or later with URP or HDRP 17.7 or later. Choose the render pipeline in your project. Unishape detects the installed packages and compiles the corresponding integration.

From the project directory, run the [OpenUPM CLI](https://openupm.com/docs/getting-started.html) command.

```bash
openupm add com.codomaster.unishape
```

To pin this release with Git, open **Window → Package Management → Package Manager**, choose **Install package from git URL** and paste the address below. Use a single installation method.

```text
https://github.com/KurbanismailovZaur/Unishape.git#v1.0.0
```

If you use assembly definitions, add a reference to `Unishape`. Only scripts that use the optional `Label` class also need `Unishape.TMP` and `Unity.TextMeshPro`.

## URP

1. Open the pipeline asset used by the current quality level. Select the Renderer Data asset used by your camera.
2. Run **Tools → Unishape → Add to selected URP renderer**. Check **Renderer Features** for one active **Unishape** entry.
3. Repeat this for every other renderer used by a camera that should show commands. Keep Render Graph enabled.

The feature submits `Draw.Command` batches. Components backed by a `MeshRenderer` also render through Unity’s regular object passes.

## HDRP

Enable **Custom Pass** in HDRP and in the active camera’s Frame Settings. Unishape registers two global passes, before transparent objects and before post-processing. You do not need a volume in your scene.

## Render the sample

1. In Package Manager, select **Unishape → Samples → Vector Gallery → Import**.
2. In an empty scene, place an orthographic camera at `(0, 0, -10)` with zero rotation and **Size** set to `4.5`. Use a landscape view such as 16∶9.
3. Add `VectorGallery` to an empty object at the origin. Enter Play Mode. The progress ring and the curve should move. Disable **Animate** to set **Progress** by hand.

![Vector Gallery in the URP Player](../images/Gallery.png)

![The same sample in the HDRP Player with post-processing](../images/GalleryHDRP.png)

The HDRP image uses the same component and camera framing. Its bloom and exposure come from the project’s post-processing settings.

---

[Contents](README.md) · [Русский](../ru/install.md) · [Notion](https://mashabela.notion.site/43eb35befbee81be9d3cc006ce8b8b01) · [Next → Drawing from a script](drawing.md)
