using System.Collections.Generic;
using UnityEngine;

namespace Unishape
{
    /// <summary>Единичные тела с центром в начале координат. Высота вдоль Y, диаметр равен единице.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class SolidMeshes
    {
        private static readonly Dictionary<(Solid, int), Mesh> _cache = new();

        internal static Mesh Get(Solid kind, int detail)
        {
            detail = Mathf.Clamp(detail, 3, 96);
            if (kind == Solid.Ellipsoid)
                kind = Solid.Sphere;
            if (kind is Solid.Pyramid or Solid.Cuboid or Solid.Octahedron)
                detail = 4;
            if (_cache.TryGetValue((kind, detail), out var mesh) && mesh)
                return mesh;
            mesh = new Builder().Create(kind, detail);
            _cache[(kind, detail)] = mesh;
            return mesh;
        }

        internal static void Clear()
        {
            foreach (var mesh in _cache.Values)
                ResourcesCache.Release(mesh);
            _cache.Clear();
        }

        private sealed class Builder
        {
            private readonly List<Vector3> _positions = new();
            private readonly List<Vector3> _normals = new();
            private readonly List<int> _indices = new();
            private int _ring = -1;

            private int Add(Vector3 position, Vector3 normal)
            {
                _normals.Add(normal);
                _positions.Add(position);
                return _positions.Count - 1;
            }

            private void Triangle(int a, int b, int c)
            {
                _indices.Add(a);
                _indices.Add(b);
                _indices.Add(c);
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                Triangle(Add(a, normal), Add(b, normal), Add(c, normal));
            }

            private static Vector3 Radial(int index, int sides, float rotation = 0)
            {
                float angle = (index + rotation) * (Mathf.PI * 2 / sides);
                return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            }

            private void Ring(int sides, float y, float radius, float normalY, float normalRadius)
            {
                int row = _positions.Count;
                for (int i = 0; i < sides; i++)
                {
                    Vector3 direction = Radial(i, sides);
                    Add(direction * radius + Vector3.up * y, direction * normalRadius + Vector3.up * normalY);
                }
                if (_ring >= 0)
                    Join(_ring, row, sides);
                _ring = row;
            }

            private void Join(int lower, int upper, int sides)
            {
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Triangle(lower + i, upper + i, upper + j);
                    Triangle(lower + i, upper + j, lower + j);
                }
            }

            private void Pole(int row, int sides, bool top)
            {
                Vector3 normal = top ? Vector3.up : Vector3.down;
                int index = Add(normal * 0.5f, normal);
                for (int i = 0; i < sides; i++)
                {
                    int a = row + i, b = row + (i + 1) % sides;
                    Triangle(index, top ? b : a, top ? a : b);
                }
            }

            private void Rounded(Solid kind, int sides)
            {
                bool torus = kind == Solid.Torus;
                bool capsule = kind == Solid.Capsule;
                int rings = 2 * Mathf.Max(3, sides / 4);
                // Параметрических UV нет. Для полюсов хватит по вершине, у тора замыкаем первое кольцо.
                int first = _positions.Count;
                for (int i = torus ? 0 : 1; i < rings; i++)
                {
                    float angle = Mathf.PI * (torus ? 2f * i / rings : (float)i / rings - 0.5f);
                    float sn = Mathf.Sin(angle), cs = Mathf.Cos(angle);
                    if (torus)
                        Ring(sides, 0.125f * sn, 0.375f + 0.125f * cs, sn, cs);
                    else if (capsule)
                    {
                        float y = (i > rings / 2 ? 0.25f : -0.25f) + 0.25f * sn;
                        Ring(sides, y, 0.5f * cs, sn, 0.5f * cs);
                        if (i == rings / 2)
                            Ring(sides, 0.25f, 0.5f, 0, 0.5f);
                    }
                    else
                        Ring(sides, 0.5f * sn, 0.5f * cs, sn, cs);
                }
                if (torus)
                    Join(_ring, first, sides);
                else
                {
                    Pole(first, sides, false);
                    Pole(_ring, sides, true);
                }
            }

            private void Faceted(Solid kind, int sides)
            {
                float radius = kind is Solid.Cuboid or Solid.Pyramid ? Mathf.Sqrt(0.5f) : 0.5f;
                float topScale = kind switch
                {
                    Solid.Pyramid or Solid.Cone => 0,
                    Solid.Frustum => 0.5f,
                    _ => 1
                };
                var top = Vector3.up * 0.5f;
                var bottom = -top;
                // Крышки цилиндра и кольца боковой поверхности должны иметь общие позиции.
                float rotation = kind == Solid.Cylinder ? 0 : 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    Vector3 p = Radial(i, sides, rotation) * radius;
                    Vector3 q = Radial((i + 1) % sides, sides, rotation) * radius;
                    if (kind == Solid.Octahedron)
                    {
                        Face(p, top, q);
                        Face(p, q, bottom);
                        continue;
                    }

                    Face(bottom, bottom + p, bottom + q);
                    if (topScale > 0)
                        Face(top, top + q * topScale, top + p * topScale);
                    if (kind == Solid.Cylinder)
                        continue;
                    Face(bottom + p, top + p * topScale, bottom + q);
                    if (topScale > 0)
                        Face(bottom + q, top + p * topScale, top + q * topScale);
                }

                if (kind == Solid.Cylinder)
                {
                    Ring(sides, -0.5f, 0.5f, 0, 1);
                    Ring(sides, 0.5f, 0.5f, 0, 1);
                }
            }

            internal Mesh Create(Solid kind, int sides)
            {
                if (kind is Solid.Sphere or Solid.Capsule or Solid.Torus)
                    Rounded(kind, sides);
                else
                    Faceted(kind, sides);

                Mesh mesh = new() { name = $"Unishape {kind} {sides}", hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(_positions);
                mesh.SetNormals(_normals);
                mesh.SetTriangles(_indices, 0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
