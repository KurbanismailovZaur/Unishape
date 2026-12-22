using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unishape
{
    // Между записью и исполнением пользователь может изменить или освободить исходный путь.
    internal sealed class PathBuffer
    {
        internal readonly Mesh Mesh = new() { name = "Unishape path", hideFlags = HideFlags.HideAndDontSave };
        internal int Readers;
        private bool _retired;

        internal PathBuffer() => Mesh.MarkDynamic();

        internal void Retire()
        {
            _retired = true;
            if (Readers == 0)
                ResourcesCache.Release(Mesh);
        }

        internal void Done()
        {
            if (--Readers == 0 && _retired)
                ResourcesCache.Release(Mesh);
        }
    }

    /// <summary>Переиспользуемый путь. Изменение цвета, трансформации и толщины не меняет топологию.</summary>
    public abstract class PointPath : IDisposable
    {
        private protected readonly List<Vector3> Points = new();
        private protected readonly List<int> Triangles = new();
        private protected readonly List<Vector3> Vertices = new();
        private protected readonly List<Vector3> Directions = new();

        private PathBuffer _buffer;
        private int _lastKey;
        private bool _dirty = true;
        private bool _disposed;

        public int Count => Points.Count;
        public int RebuildCount { get; private set; }

        public Vector3 this[int index]
        {
            get => Points[index];
            set
            {
                Check();
                if (Points[index].Equals(value)) return;
                Points[index] = value;
                _dirty = true;
            }
        }

        internal void Check()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(PointPath));
        }

        public void AddPoint(Vector3 point)
        {
            Check();
            Points.Add(point);
            _dirty = true;
        }

        public void AddPoints(IReadOnlyList<Vector3> points)
        {
            Check();
            if (points == null)
                throw new ArgumentNullException(nameof(points));
            for (int i = 0; i < points.Count; i++)
                AddPoint(points[i]);
        }

        public void Clear()
        {
            Check();
            Points.Clear();
            _dirty = true;
        }

        public void ArcTo(Vector3 center, float radius, float from, float to, int segments)
        {
            segments = Mathf.Clamp(segments, 1, 4096);
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(from, to, (float)i / segments);
                AddPoint(center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        public void BezierTo(Vector3 firstControl, Vector3 secondControl, Vector3 end, int segments)
        {
            Check();
            if (Count == 0)
                throw new InvalidOperationException("Set the first point before BezierTo.");
            var start = Points[Count - 1];
            segments = Mathf.Clamp(segments, 1, 4096);
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments, u = 1 - t;
                AddPoint(u * u * u * start + 3 * t * u * u * firstControl + 3 * t * t * u * secondControl + t * t * t * end);
            }
        }

        private protected abstract void Tessellate(int key);

        internal PathBuffer Prepare(int key)
        {
            Check();
            if (!_dirty && key == _lastKey && (_buffer == null || _buffer.Mesh))
                return Triangles.Count == 0 ? null : _buffer;

            Vertices.Clear();
            Triangles.Clear();
            Directions.Clear();
            Tessellate(key);
            _lastKey = key;
            _dirty = false;
            if (Triangles.Count == 0)
                return null;

            if (_buffer == null || _buffer.Readers > 0 || !_buffer.Mesh)
            {
                _buffer?.Retire();
                _buffer = new PathBuffer();
            }

            Mesh mesh = _buffer.Mesh;
            mesh.Clear();
            var format = Vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            if (mesh.indexFormat != format)
                mesh.indexFormat = format;
            mesh.SetVertices(Vertices);
            if (Directions.Count != 0)
                mesh.SetNormals(Directions);
            mesh.SetTriangles(Triangles, 0);
            RebuildCount++;
            return _buffer;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _buffer?.Retire();
            _buffer = null;
            Points.Clear();
            _disposed = true;
        }
    }
}
