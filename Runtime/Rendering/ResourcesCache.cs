using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Factor = UnityEngine.Rendering.BlendMode;

namespace Unishape
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class ResourcesCache
    {
        private static readonly Dictionary<Surface, Material> _materials = new();
        private static readonly Dictionary<Surface, Material> _volumes = new();
        private static Mesh _plane;
        private static Shader _shader;

        internal static bool Linear { get; private set; } = QualitySettings.activeColorSpace == ColorSpace.Linear;
        internal static bool Instancing { get; private set; } = SystemInfo.supportsInstancing;

        internal static Mesh Plane
        {
            get
            {
                if (_plane)
                    return _plane;

                _plane = new Mesh
                {
                    name = "Unishape plane", hideFlags = HideFlags.HideAndDontSave,
                    vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                _plane.UploadMeshData(true);
                return _plane;
            }
        }

        internal static Material Get(in Surface surface, bool volume = false)
        {
            var pool = volume ? _volumes : _materials;
            if (pool.TryGetValue(surface, out var cached) && cached)
                return cached;

            if (!_shader)
                _shader = Resources.Load<Shader>("Unishape/Vector");

            var material = new Material(_shader)
            {
                name = $"Unishape {surface.Blend} {surface.Depth}",
                hideFlags = HideFlags.HideAndDontSave,
                enableInstancing = Instancing
            };
            bool opaque = surface.Blend == BlendMode.Opaque;
            var (source, target, op) = surface.Blend switch
            {
                BlendMode.Opaque => (Factor.One, Factor.Zero, BlendOp.Add),
                BlendMode.Additive => (Factor.SrcAlpha, Factor.One, BlendOp.Add),
                BlendMode.Multiply => (Factor.DstColor, Factor.Zero, BlendOp.Add),
                BlendMode.Screen => (Factor.One, Factor.OneMinusSrcColor, BlendOp.Add),
                BlendMode.Premultiplied => (Factor.One, Factor.OneMinusSrcAlpha, BlendOp.Add),
                BlendMode.Subtract => (Factor.SrcAlpha, Factor.One, BlendOp.ReverseSubtract),
                BlendMode.Darken => (Factor.One, Factor.One, BlendOp.Min),
                BlendMode.Lighten => (Factor.One, Factor.One, BlendOp.Max),
                _ => (Factor.SrcAlpha, Factor.OneMinusSrcAlpha, BlendOp.Add)
            };
            material.SetInt("_Src", (int)source);
            material.SetInt("_Dst", (int)target);
            material.SetInt("_Op", (int)op);
            material.SetInt("_Mode", (int)surface.Blend);
            material.SetInt("_Write", opaque ? 1 : 0);
            material.SetInt("_Test", (int)surface.Depth);
            // Младшие 4 бита доступны в URP, два старших зарезервированы под пользовательские маски HDRP.
            material.SetInt("_Ref", surface.Stencil & 15);
            material.SetInt("_HDRef", (surface.Stencil & 3) << 6);
            if (surface.StencilPass != StencilOp.Keep)
                material.EnableKeyword("US_MASK");
            material.SetInt("_Cmp", (int)surface.StencilTest);
            material.SetInt("_Action", (int)surface.StencilPass);
            material.renderQueue = surface.Queue >= 0 ? surface.Queue : opaque ? 2000 : 3000;
            if (volume)
            {
                material.EnableKeyword("US_VOLUME");
                material.SetInt("_Cull", (int)CullMode.Back);
            }
            pool[surface] = material;
            return material;
        }

        internal static void Release(Object item)
        {
            if (!item)
                return;

            if (Application.isPlaying)
                Object.Destroy(item);
            else
                Object.DestroyImmediate(item);
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void WatchReload()
        {
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Reset;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Reset;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            FrameQueue.Reset();
            foreach (var material in _materials.Values)
                Release(material);
            _materials.Clear();
            foreach (var material in _volumes.Values)
                Release(material);
            _volumes.Clear();
            Release(_plane);
            _plane = null;
            _shader = null;
            Linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Instancing = SystemInfo.supportsInstancing;
            SolidMeshes.Clear();
            Draw.Restart();
        }
    }
}
