using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Unishape
{
    // Регистрация без объектов на сцене. При выключенной перезагрузке домена HDRP очищает список до BeforeSceneLoad.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class HighDefinitionBridge
    {
        private sealed class StagePass : CustomPass
        {
            internal DrawStage Stage;

            protected override void Execute(CustomPassContext context)
            {
                var layer = FrameQueue.Schedule(context.hdCamera.camera, Stage);
                if (layer == null)
                    return;

                foreach (var b in layer.Items)
                {
                    if (!b.Mesh || !b.Material)
                        continue;
                    if (b.Count > 1)
                        context.cmd.DrawMeshInstanced(b.Mesh, b.Submesh, b.Material, 0, b.Transforms, b.Count, b.Block);
                    else
                        context.cmd.DrawMesh(b.Mesh, b.Transforms[0], b.Material, b.Submesh, 0, b.Block);
                }
            }
        }

        private static readonly StagePass _before = Make(DrawStage.BeforeTransparents);
        private static readonly StagePass _after = Make(DrawStage.AfterTransparents);

        private static StagePass Make(DrawStage stage) => new()
        {
            name = $"Unishape {stage}",
            Stage = stage,
            enabled = false,
            targetColorBuffer = CustomPass.TargetBuffer.Camera,
            targetDepthBuffer = CustomPass.TargetBuffer.Camera
        };

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            CustomPassVolume.UnregisterGlobalCustomPass(_before);
            CustomPassVolume.UnregisterGlobalCustomPass(_after);
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.BeforeTransparent, _before);
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.BeforePostProcess, _after);
            FrameQueue.OnLayerOpened -= Open;
            FrameQueue.OnLayerOpened += Open;
            RenderPipelineManager.beginCameraRendering -= Prepare;
            RenderPipelineManager.beginCameraRendering += Prepare;
        }

        private static void Open(DrawStage stage)
        {
            if (stage == DrawStage.BeforeTransparents)
                _before.enabled = true;
            else
                _after.enabled = true;
        }

        private static void Prepare(ScriptableRenderContext context, Camera camera)
        {
            _before.enabled = FrameQueue.Pending(camera, DrawStage.BeforeTransparents);
            _after.enabled = FrameQueue.Pending(camera, DrawStage.AfterTransparents);
        }
    }
}
