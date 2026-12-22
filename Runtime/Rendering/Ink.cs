using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unishape
{
    internal enum Form
    {
        Mesh, Disc, Box, Segment, Sector, Triangle, Quad, Texture, Symbol, LocalTriangle, LocalSegment, Path
    }

    // Данные общие для MeshRenderer и команд. Размеры в локальных единицах, угол в радианах.
    internal struct Ink
    {
        internal Vector4 Shape, Options, Offset;
        internal Vector4 A, B, C, D;

        internal Ink(Form form, float x, float y, float stroke, in Paint paint, Vector3 options = default, Vector4 offset = default)
        {
            Shape = new Vector4((float)form, x, y, stroke);
            Options = new Vector4(options.x, options.y, options.z, (float)paint.Mode);
            Offset = offset;
            var linear = ResourcesCache.Linear;
            A = linear ? paint.A.linear : paint.A;
            B = paint.Mode == GradientMode.Solid ? default : linear ? paint.B.linear : paint.B;
            C = paint.Mode != GradientMode.FourCorners ? default : linear ? paint.C.linear : paint.C;
            D = paint.Mode != GradientMode.FourCorners ? default : linear ? paint.D.linear : paint.D;
        }

        // Для тела достаточно двух векторов. Размер в локальных осях сохраняет общий меш для всех экземпляров.
        internal static Ink Volume(Vector3 size, float lighting, Color color) => new()
        {
            Shape = new Vector4(size.x, size.y, size.z, Mathf.Clamp01(lighting)),
            A = ResourcesCache.Linear ? color.linear : color
        };

        internal static Ink Uniform(Vector4 shape, Color color, Vector4 options = default) => new()
        {
            Shape = shape,
            Options = options,
            A = ResourcesCache.Linear ? color.linear : color
        };

        // У одиночной команды блок всегда пуст. Не передаём нулевые параметры и неиспользуемые цвета.
        internal void Write(MaterialPropertyBlock block)
        {
            block.SetVector(Keys.Shape, Shape);
            block.SetVector(Keys.A, A);
            if (!Options.Equals(Vector4.zero)) block.SetVector(Keys.Options, Options);
            if (!Offset.Equals(Vector4.zero)) block.SetVector(Keys.Offset, Offset);
            if (Options.w == 0) return;
            block.SetVector(Keys.B, B);
            if (Options.w != (float)GradientMode.FourCorners) return;
            block.SetVector(Keys.C, C);
            block.SetVector(Keys.D, D);
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class Keys
    {
        public static readonly int Shape = Shader.PropertyToID("_USShape");
        public static readonly int Options = Shader.PropertyToID("_USOptions");
        public static readonly int Offset = Shader.PropertyToID("_USOffset");
        public static readonly int A = Shader.PropertyToID("_USColorA");
        public static readonly int B = Shader.PropertyToID("_USColorB");
        public static readonly int C = Shader.PropertyToID("_USColorC");
        public static readonly int D = Shader.PropertyToID("_USColorD");
        public static readonly int Texture = Shader.PropertyToID("_MainTex");
    }

    internal readonly struct Surface : IEquatable<Surface>
    {
        public readonly BlendMode Blend;
        public readonly CompareFunction Depth;
        public readonly int Queue;
        public readonly byte Stencil;
        public readonly CompareFunction StencilTest;
        public readonly StencilOp StencilPass;

        public Surface(BlendMode blend, CompareFunction depth, int queue = -1, byte stencil = 0,
            CompareFunction stencilTest = CompareFunction.Always, StencilOp stencilPass = StencilOp.Keep)
        {
            Blend = blend;
            Depth = depth;
            Queue = queue;
            Stencil = stencil;
            StencilTest = stencilTest;
            StencilPass = stencilPass;
        }

        public bool Equals(Surface other) => Blend == other.Blend && Depth == other.Depth && Queue == other.Queue &&
            Stencil == other.Stencil && StencilTest == other.StencilTest && StencilPass == other.StencilPass;

        public override bool Equals(object obj) => obj is Surface other && Equals(other);
        public override int GetHashCode() => (int)Blend ^ ((int)Depth << 5) ^ (Queue << 9) ^
            (Stencil << 21) ^ ((int)StencilTest << 13) ^ ((int)StencilPass << 17);
    }
}
