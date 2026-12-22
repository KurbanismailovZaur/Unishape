using UnityEngine;
using UnityEngine.Rendering;

namespace Unishape
{
    /// <summary>Рисует для активных камер с учётом их масок. Переопределения OnEnable/OnDisable вызывают базовый метод.</summary>
    public abstract class ShapeDrawer : MonoBehaviour
    {
        [SerializeField] private bool _respectCullingMask = true;

        public bool RespectCullingMask { get => _respectCullingMask; set => _respectCullingMask = value; }

        public virtual void OnEnable() => RenderPipelineManager.beginCameraRendering += Render;
        public virtual void OnDisable() => RenderPipelineManager.beginCameraRendering -= Render;

        private void Render(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType is CameraType.Preview or CameraType.Reflection)
                return;
            if (_respectCullingMask && (camera.cullingMask & (1 << gameObject.layer)) == 0)
                return;
            DrawFrame(camera);
        }

        public abstract void DrawFrame(Camera camera);
    }
}
