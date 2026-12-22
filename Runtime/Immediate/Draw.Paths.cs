using System;
using UnityEngine;

namespace Unishape
{
    public static partial class Draw
    {
        public static void Polygon(PolygonPath path, Color color) => Polygon(path, PolygonTriangulation.EarClipping, color);

        public static void Polygon(PolygonPath path, PolygonTriangulation method, Color color)
        {
            if (path == null)
                throw new ArgumentNullException(nameof(path));
            var buffer = path.Prepare((int)method);
            if (buffer == null)
                return;
            var layer = Current();
            layer.Retain(buffer);
            layer.Append(buffer.Mesh, _state.Surface, null, _state.Matrix, new Ink(Form.Mesh, 0, 0, 0, color * _state.Tint));
        }

        public static void Polyline(PolylinePath path, bool closed, float thickness, Color color)
        {
            if (path == null)
                throw new ArgumentNullException(nameof(path));
            path.Check();
            if (path.Count < 2 || thickness <= 0)
                return;

            if (_state.Polyline == PolylineGeometry.Billboard || _state.UseDashes)
            {
                var mode = _state.Polyline == PolylineGeometry.Flat2D ? LineGeometry.Flat2D : LineGeometry.Billboard;
                var cap = _state.Join == PolylineJoins.Round ? LineEndCap.Round : LineEndCap.Square;
                int count = closed && path.Count > 2 ? path.Count : path.Count - 1;
                float phase = 0;
                for (int i = 0; i < count; i++)
                {
                    var a = path[i];
                    var b = path[(i + 1) % path.Count];
                    Stroke(a, b, thickness, color, mode, cap, phase);
                    phase += Vector3.Distance(a, b);
                }
                return;
            }

            var buffer = path.Prepare(((int)_state.Join << 1) | (closed ? 1 : 0));
            if (buffer == null)
                return;
            var layer = Current();
            layer.Retain(buffer);
            float width = Width(thickness, _state.Matrix.GetColumn(3));
            layer.Append(buffer.Mesh, _state.Surface, null, _state.Matrix, new Ink(Form.Path, width * 0.5f, 0, 0, color * _state.Tint));
        }
    }
}
