using System;
using UnityEngine;

namespace Unishape
{
    public static partial class Draw
    {
        /// <summary>Запечённое тело с заданным масштабом. У тора высота кольца равна четверти масштаба Y.</summary>
        public static void Shape3D(Solid kind, Vector3 center, Quaternion rotation, Vector3 size, Color color,
            int detail = 24, float lighting = 1)
        {
            if (size.x <= 0 || size.y <= 0 || size.z <= 0)
                return;
            if (_context.Detail != detail || _context.SolidKind != kind || ReferenceEquals(_context.SolidMesh, null))
            {
                _context.SolidMesh = SolidMeshes.Get(kind, detail);
                _context.Detail = detail;
                _context.SolidKind = kind;
            }
            var transform = rotation.Equals(Quaternion.identity) ? At(center) : At(center, rotation);
            var data = Ink.Volume(size, lighting, _state.Tinted ? color * _state.Tint : color);
            Current().Append(_context.SolidMesh, _state.Surface, null, transform, data, true);
        }

        public static void Sphere(Vector3 center, float radius, Color color, int detail = 24) =>
            Shape3D(Solid.Sphere, center, Quaternion.identity, Vector3.one * (radius * 2), color, detail);

        public static void Cuboid(Vector3 center, Quaternion rotation, Vector3 size, Color color) =>
            Shape3D(Solid.Cuboid, center, rotation, size, color);

        public static void Cone(Vector3 center, Quaternion rotation, float radius, float height, Color color, int sides = 24) =>
            Shape3D(Solid.Cone, center, rotation, new Vector3(2 * radius, height, 2 * radius), color, sides);

        public static void Cylinder(Vector3 center, Quaternion rotation, float radius, float height, Color color, int sides = 24) =>
            Shape3D(Solid.Cylinder, center, rotation, new Vector3(2 * radius, height, 2 * radius), color, sides);

        public static void Torus(Vector3 center, Quaternion rotation, float radius, Color color, int detail = 32) =>
            Shape3D(Solid.Torus, center, rotation, Vector3.one * (2 * radius), color, detail);

        /// <summary>Отправляет меш с готовым материалом. Ресурсы остаются у вызывающего до завершения рендера.</summary>
        public static void CustomMesh(Mesh mesh, Material material, Matrix4x4 localTransform, int submesh = 0)
        {
            if (!mesh || !material)
                throw new ArgumentException("Supply both a mesh and a material.");
            if ((uint)submesh >= mesh.subMeshCount)
                throw new ArgumentOutOfRangeException(nameof(submesh));
            Current().Custom(mesh, material, submesh, _state.Matrix * localTransform);
        }
    }
}
