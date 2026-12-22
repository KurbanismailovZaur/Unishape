using UnityEngine;

namespace Unishape
{
    public static partial class Draw
    {
        public static void Line(Vector3 a, Vector3 b, float thickness, Paint paint) =>
            Stroke(a, b, thickness, paint, _state.Line, _state.Cap, 0);

        private static void Stroke(Vector3 a, Vector3 b, float thickness, in Paint paint, LineGeometry geometry, LineEndCap cap, float phase)
        {
            if (thickness <= 0)
                return;
            if (geometry == LineGeometry.Flat2D && _state.Space == ThicknessSpace.Meters && a.z == b.z)
            {
                float dx = b.x - a.x, dy = b.y - a.y;
                float len = Mathf.Sqrt(dx * dx + dy * dy);
                if (len <= 0.0000001f)
                    return;
                float invLength = 1f / len;
                dx *= invLength;
                dy *= invLength;
                var m = new Matrix4x4
                {
                    m00 = dx, m10 = dy, m01 = -dy, m11 = dx,
                    m03 = (a.x + b.x) * 0.5f, m13 = (a.y + b.y) * 0.5f,
                    m22 = 1, m23 = a.z, m33 = 1
                };
                // Преобразуем обе оси из локальной плоскости, сохраняя неравномерный масштаб.
                if (_state.Transformed)
                    m = _state.Matrix * m;
                if (_state.UseDashes)
                    Segment(m, len * 0.5f, thickness * 0.5f, paint, cap, phase, 1);
                else if (paint.Mode == GradientMode.Solid)
                {
                    var color = _state.Tinted ? paint.A * _state.Tint : paint.A;
                    Emit(m, Ink.Uniform(new Vector4((float)Form.Segment, len * 0.5f, thickness * 0.5f, 0),
                        color, new Vector4((int)cap, 0)));
                }
                else
                    Emit(m, new Ink(Form.Segment, len * 0.5f, thickness * 0.5f, 0, Brush(paint), new Vector3((int)cap, 0)));
                return;
            }

            Vector3 direction = b - a;
            float length = direction.magnitude;
            if (length <= 0.0000001f)
                return;
            direction /= length;
            Vector3 center = (a + b) * 0.5f;
            Vector3 worldCenter = _state.Matrix.MultiplyPoint3x4(center);
            if (geometry == LineGeometry.Volumetric3D)
            {
                float diameter = Width(thickness, worldCenter);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, direction);
                Cylinder(center, rotation, diameter * 0.5f, length, paint.A, 12);
                if (cap == LineEndCap.Round)
                {
                    Sphere(a, diameter * 0.5f, paint.A, 12);
                    Sphere(b, diameter * 0.5f, paint.Mode == GradientMode.Solid ? paint.A : paint.B, 12);
                }
                return;
            }

            var x = _state.Matrix.MultiplyVector(direction);
            Vector3 normal = geometry == LineGeometry.Billboard ? _context.Forward : _state.Matrix.GetColumn(2);
            var side = Vector3.Cross(normal, x);
            float mag = side.magnitude;
            if (mag <= 0.00000001f)
                return;
            float scale = x.magnitude;
            side *= (_state.Space == ThicknessSpace.Meters ? scale : 1) / mag;
            bool screen = _state.Space != ThicknessSpace.Meters;
            if (screen)
            {
                x /= scale;
                length *= scale;
            }
            float half = Width(thickness, worldCenter, false) * 0.5f;
            Segment(Basis(worldCenter, x, side, normal), length * 0.5f, half, paint, cap, phase, screen ? scale : 1);
        }

        private static void Segment(in Matrix4x4 basis, float halfLength, float halfWidth, in Paint paint,
            LineEndCap cap, float phase, float scale)
        {
            var options = new Vector3((int)cap, 0);
            if (_state.UseDashes)
            {
                var dash = _state.Dash;
                options.y = dash.Length * scale;
                options.z = (dash.Gap + dash.Length) * scale;
                phase = (phase + dash.Offset) * scale;
                options.x = dash.Type == DashType.Round ? (float)LineEndCap.Round : 0;
            }

            Emit(basis, new Ink(Form.Segment, halfLength, halfWidth, 0, Brush(paint), options,
                new Vector4(0, 0, 0, phase)));
        }

        public static void Bezier(Vector3 a, Vector3 controlA, Vector3 controlB, Vector3 b,
            float thickness, Color color, int segments = 20)
        {
            segments = Mathf.Clamp(segments, 2, 1024);
            var previous = a;
            float phase = 0;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments, u = 1 - t;
                var point = u * u * u * a + 3 * t * u * u * controlA + 3 * t * t * u * controlB + t * t * t * b;
                Stroke(previous, point, thickness, color, _state.Line, _state.Cap, phase);
                phase += Vector3.Distance(previous, point);
                previous = point;
            }
        }
    }
}
