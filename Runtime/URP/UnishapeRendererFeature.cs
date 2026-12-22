using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Unishape
{
    [DisallowMultipleRendererFeature("Unishape")]
    public sealed class UnishapeRendererFeature : ScriptableRendererFeature
    {
        private sealed class Pass : ScriptableRenderPass
        {
            private sealed class Payload
            {
                internal Layer Layer;
            }

            internal Layer Layer;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                var color = resources.activeColorTexture;
                if (!color.IsValid())
                    return;

                using var pass = graph.AddRasterRenderPass<Payload>("Unishape", out var data);
                data.Layer = Layer;
                pass.SetRenderAttachment(color, 0, AccessFlags.Write);
                var depth = resources.activeDepthTexture;
                if (depth.IsValid())
                    pass.SetRenderAttachmentDepth(depth, Layer.NeedsDepthWrite ? AccessFlags.ReadWrite : AccessFlags.Read);

                pass.SetRenderFunc(static (Payload payload, RasterGraphContext ctx) =>
                {
                    foreach (var b in payload.Layer.Items)
                    {
                        if (!b.Mesh || !b.Material)
                            continue;
                        if (b.Count > 1)
                            ctx.cmd.DrawMeshInstanced(b.Mesh, b.Submesh, b.Material, 0, b.Transforms, b.Count, b.Block);
                        else
                            ctx.cmd.DrawMesh(b.Mesh, b.Transforms[0], b.Material, b.Submesh, 0, b.Block);
                    }
                });
            }

            public override void OnCameraCleanup(CommandBuffer cmd) => Layer = null;
        }

        private Pass _before, _after;

        public override void Create()
        {
            _before = new Pass { renderPassEvent = RenderPassEvent.AfterRenderingSkybox };
            _after = new Pass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            _before.Layer = FrameQueue.Schedule(camera, DrawStage.BeforeTransparents);
            _after.Layer = FrameQueue.Schedule(camera, DrawStage.AfterTransparents);
            if (_before.Layer != null)
                renderer.EnqueuePass(_before);
            if (_after.Layer != null)
                renderer.EnqueuePass(_after);
        }
    }
}
