using System;
using UnityEngine;

namespace Unishape
{
    // Размер одного пакета не зависит от числа остальных фигур. Память растёт только при повторении геометрии.
    internal sealed class Batch
    {
        internal readonly MaterialPropertyBlock Block = new();
        internal Matrix4x4[] Transforms = new Matrix4x4[1];
        internal int Count;
        internal Mesh Mesh;
        internal Material Material;
        internal Texture Texture;
        internal Surface Surface;
        internal int Submesh;
        internal bool External;

        private Ink _first;
        private Vector4[] _geometry, _parameters, _offsets, _a, _b, _c, _d;
        private bool _volume, _offset, _gradient, _corners;

        internal void Begin(Mesh mesh, in Surface surface, Texture texture, bool volume)
        {
            _volume = volume;
            Mesh = mesh;
            Texture = texture;
            Surface = surface;
            Material = ResourcesCache.Get(surface, volume);
        }

        private void Reserve(int capacity)
        {
            Array.Resize(ref Transforms, capacity);
            Array.Resize(ref _geometry, capacity);
            Array.Resize(ref _parameters, capacity);
            Array.Resize(ref _offsets, capacity);
            Array.Resize(ref _a, capacity);
            if (_gradient) Array.Resize(ref _b, capacity);
            if (_corners)
            {
                Array.Resize(ref _c, capacity);
                Array.Resize(ref _d, capacity);
            }
        }

        private void Write(int index, in Ink ink)
        {
            _geometry[index] = ink.Shape;
            _a[index] = ink.A;
            if (_volume)
                return;
            _parameters[index] = ink.Options;
            _offsets[index] = ink.Offset;
            _offset |= !ink.Offset.Equals(Vector4.zero);
            if (ink.Options.w == 0)
                return;

            // Канал читается шейдером только для экземпляра с соответствующим градиентом.
            if (!_gradient)
            {
                if (_b == null || _b.Length < Transforms.Length)
                    _b = new Vector4[Transforms.Length];
                _gradient = true;
            }
            _b[index] = ink.B;
            if (ink.Options.w != (float)GradientMode.FourCorners)
                return;

            if (!_corners)
            {
                if (_c == null || _c.Length < Transforms.Length)
                {
                    _c = new Vector4[Transforms.Length];
                    _d = new Vector4[Transforms.Length];
                }
                _corners = true;
            }
            _c[index] = ink.C;
            _d[index] = ink.D;
        }

        internal void Add(in Matrix4x4 transform, in Ink ink)
        {
            if (Count == 0)
                _first = ink;
            else
            {
                if (Count == Transforms.Length)
                    Reserve(Mathf.Max(8, Count * 2));
                if (Count == 1)
                    Write(0, _first);
                Write(Count, ink);
            }
            Transforms[Count++] = transform;
        }

        internal void Upload()
        {
            if (External)
                return;
            if (Texture)
                Block.SetTexture(Keys.Texture, Texture);
            if (Count == 1)
            {
                if (_volume)
                {
                    Block.SetVector(Keys.Shape, _first.Shape);
                    Block.SetVector(Keys.A, _first.A);
                }
                else
                    _first.Write(Block);
                return;
            }

            Block.SetVectorArray(Keys.Shape, _geometry);
            Block.SetVectorArray(Keys.A, _a);
            if (_volume)
                return;
            Block.SetVectorArray(Keys.Options, _parameters);
            if (_offset)
                Block.SetVectorArray(Keys.Offset, _offsets);
            if (_gradient)
                Block.SetVectorArray(Keys.B, _b);
            if (_corners)
            {
                Block.SetVectorArray(Keys.C, _c);
                Block.SetVectorArray(Keys.D, _d);
            }
        }

        internal void Recycle()
        {
            Block.Clear();
            Count = Submesh = 0;
            Mesh = null;
            Material = null;
            Texture = null;
            External = _gradient = _offset = _corners = false;
        }
    }
}
