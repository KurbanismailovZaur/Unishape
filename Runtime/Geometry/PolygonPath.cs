using System.Collections.Generic;
using UnityEngine;

namespace Unishape
{
    /// <summary>Простой многоугольник без отверстий. Триангуляция идёт в локальной плоскости XY.</summary>
    public sealed class PolygonPath : PointPath
    {
        private readonly List<int> _remaining = new();

        private static double Turn(Vector3 a, Vector3 b, Vector3 c) =>
            ((double)b.x - a.x) * (c.y - a.y) - ((double)b.y - a.y) * (c.x - a.x);

        private bool IsEar(int a, int b, int c)
        {
            Vector3 p = Vertices[a], q = Vertices[b], r = Vertices[c];
            if (Turn(p, q, r) <= 0)
                return false;

            foreach (int i in _remaining)
            {
                if (i == a || i == b || i == c) continue;
                var point = Vertices[i];
                if (Turn(p, q, point) >= 0 && Turn(q, r, point) >= 0 && Turn(r, p, point) >= 0)
                    return false;
            }
            return true;
        }

        private void Emit(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        private protected override void Tessellate(int key)
        {
            foreach (var p in Points)
                if (Vertices.Count == 0 || p != Vertices[Vertices.Count - 1])
                    Vertices.Add(p);
            if (Vertices.Count > 1 && Vertices[0] == Vertices[Vertices.Count - 1])
                Vertices.RemoveAt(Vertices.Count - 1);

            int count = Vertices.Count;
            if (count < 3)
                return;

            double area = 0;
            for (int i = 1; i < count - 1; i++)
                area += Turn(Vertices[0], Vertices[i], Vertices[i + 1]);
            if (area == 0)
                return;
            if (area < 0)
                Vertices.Reverse();

            if (key == (int)PolygonTriangulation.Convex)
            {
                for (int i = 1; i < count - 1; i++)
                    Emit(0, i, i + 1);
                return;
            }

            _remaining.Clear();
            for (int i = 0; i < count; i++)
                _remaining.Add(i);
            int next = 0, rejected = 0;
            while (_remaining.Count > 3)
            {
                int n = _remaining.Count;
                next %= n;
                int a = _remaining[(next + n - 1) % n], b = _remaining[next], c = _remaining[(next + 1) % n];
                if (Turn(Vertices[a], Vertices[b], Vertices[c]) != 0)
                {
                    if (!IsEar(a, b, c))
                    {
                        if (++rejected == n)
                        {
                            Triangles.Clear();
                            return;
                        }
                        next++;
                        continue;
                    }
                    Emit(a, b, c);
                }
                _remaining.RemoveAt(next);
                rejected = 0;
            }
            Emit(_remaining[0], _remaining[1], _remaining[2]);
        }
    }
}
