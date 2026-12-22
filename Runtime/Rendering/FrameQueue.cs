using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unishape
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class Layer
    {
        // На D3D11/12 Unity допускает гибкий размер буфера. Другие платформы используют консервативный лимит.
        internal static readonly int InstanceLimit = SystemInfo.graphicsDeviceType is
            GraphicsDeviceType.Direct3D11 or GraphicsDeviceType.Direct3D12 ? 256 : 64;
        private const int CachedBatches = 96;
        private static readonly Stack<Batch> _available = new();
        private Batch _tail;
        private readonly List<PathBuffer> _borrowed = new();

        internal void Retain(PathBuffer buffer)
        {
            _borrowed.Add(buffer);
            buffer.Readers++;
        }
        internal readonly List<Batch> Items = new(8);
        internal bool Scheduled;
        internal bool NeedsDepthWrite;

        private Batch NewBatch()
        {
            _tail = _available.Count > 0 ? _available.Pop() : new Batch();
            Items.Add(_tail);
            return _tail;
        }

        internal void Append(Mesh mesh, in Surface surface, Texture texture, in Matrix4x4 transform, in Ink ink, bool volume = false)
        {
            var batch = _tail;
            if (Scheduled)
                throw new System.InvalidOperationException("Draw before the render pass is recorded, in DrawFrame or beginCameraRendering.");
            if (batch == null || batch.External || !ReferenceEquals(batch.Mesh, mesh) ||
                !ReferenceEquals(batch.Texture, texture) || !batch.Surface.Equals(surface) ||
                batch.Count == InstanceLimit || !ResourcesCache.Instancing)
            {
                batch = NewBatch();
                batch.Begin(mesh, surface, texture, volume);
                NeedsDepthWrite |= surface.Blend == BlendMode.Opaque || surface.StencilPass != StencilOp.Keep;
            }
            batch.Add(transform, ink);
        }

        internal void Custom(Mesh mesh, Material material, int submesh, in Matrix4x4 transform)
        {
            if (Scheduled)
                throw new System.InvalidOperationException("Draw before the render pass is recorded, in DrawFrame or beginCameraRendering.");
            var batch = NewBatch();
            batch.External = true;
            batch.Submesh = submesh;
            batch.Mesh = mesh;
            batch.Material = material;
            batch.Transforms[0] = transform;
            batch.Count = 1;
            NeedsDepthWrite = true;
        }

        internal void Clear()
        {
            foreach (var batch in Items)
            {
                batch.Recycle();
                if (_available.Count < CachedBatches)
                    _available.Push(batch);
            }
            Items.Clear();
            foreach (var buffer in _borrowed)
                buffer.Done();
            _borrowed.Clear();
            NeedsDepthWrite = Scheduled = false;
            _tail = null;
        }

        internal static void Trim() => _available.Clear();
    }

    // Команды действуют до конца рендера одной камеры. Запись нескольких авторов сохраняет порядок.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class FrameQueue
    {
        private sealed class CameraLayers
        {
            internal readonly Layer Before = new();
            internal readonly Layer After = new();
            internal int Frame;

            internal Layer Get(DrawStage stage) => stage == DrawStage.BeforeTransparents ? Before : After;

            internal void Clear()
            {
                Before.Clear();
                After.Clear();
            }
        }

        private static readonly Dictionary<Camera, CameraLayers> _active = new();
        private static readonly Stack<CameraLayers> _free = new();
        private static readonly List<Camera> _expired = new();
        private static bool _subscribed;
        internal static event System.Action<DrawStage> OnLayerOpened;

        internal static bool Pending(Camera camera, DrawStage stage) =>
            _active.TryGetValue(camera, out var layers) && layers.Frame == Time.frameCount && layers.Get(stage).Items.Count != 0;

        internal static Layer For(Camera camera, DrawStage stage)
        {
            if (!_subscribed)
            {
                RenderPipelineManager.endCameraRendering += Finish;
                RenderPipelineManager.endContextRendering += Cull;
                _subscribed = true;
            }

            int frame = Time.frameCount;
            if (!_active.TryGetValue(camera, out var layers))
            {
                layers = _free.Count > 0 ? _free.Pop() : new CameraLayers();
                _active.Add(camera, layers);
            }
            else if (frame != layers.Frame)
                layers.Clear();
            layers.Frame = frame;
            OnLayerOpened?.Invoke(stage);
            return layers.Get(stage);
        }

        internal static Layer Schedule(Camera camera, DrawStage stage)
        {
            if (!_active.TryGetValue(camera, out var layers) || layers.Frame != Time.frameCount)
                return null;
            var layer = layers.Get(stage);
            if (layer.Items.Count == 0 || layer.Scheduled)
                return null;

            layer.Scheduled = true;
            foreach (Batch batch in layer.Items)
                batch.Upload();
            return layer;
        }

        internal static void Finish(ScriptableRenderContext context, Camera camera)
        {
            if (!_active.Remove(camera, out var layers))
                return;
            layers.Clear();
            if (_free.Count < 8)
                _free.Push(layers);
        }

        private static void Cull(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (_active.Count == 0)
                return;

            int frame = Time.frameCount;
            foreach (var pair in _active)
                if (!pair.Key || pair.Value.Frame != frame)
                    _expired.Add(pair.Key);
            foreach (var camera in _expired)
                Finish(context, camera);
            _expired.Clear();
        }

        internal static void Reset()
        {
            RenderPipelineManager.endCameraRendering -= Finish;
            RenderPipelineManager.endContextRendering -= Cull;
            _subscribed = false;
            foreach (var value in _active.Values)
                value.Clear();
            _active.Clear();
            _free.Clear();
            _expired.Clear();
            Layer.Trim();
        }
    }
}
