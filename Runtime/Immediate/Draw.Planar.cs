using UnityEngine;

namespace Unishape
{
    public static partial class Draw
    {
        private const float Turn = Mathf.PI * 2;

        public static void Disc(Vector3 center, float radius, Paint paint) =>
            Circle(At(center), radius, 0, paint, true);

        public static void Disc(Vector3 center, Quaternion rotation, float radius, Paint paint) =>
            Circle(At(center, rotation), radius, 0, paint, true);

        public static void Disc(Vector3 center, Vector3 normal, float radius, Paint paint) =>
            Disc(center, Quaternion.FromToRotation(Vector3.forward, normal), radius, paint);

        public static void Ring(Vector3 center, float radius, float thickness, Paint paint) =>
            Circle(At(center), radius, thickness, paint);

        public static void Ring(Vector3 center, Quaternion rotation, float radius, float thickness, Paint paint) =>
            Circle(At(center, rotation), radius, thickness, paint);

        public static void Ring(Vector3 center, Vector3 normal, float radius, float thickness, Paint paint) =>
            Ring(center, Quaternion.FromToRotation(Vector3.forward, normal), radius, thickness, paint);

        private static void Circle(in Matrix4x4 transform, float radius, float thickness, Paint paint, bool filled = false)
        {
            if (radius <= 0 || (!filled && thickness <= 0))
                return;
            float width = thickness > 0 ? Width(thickness, transform.GetColumn(3)) : 0;
            float outer = radius + width * 0.5f;
            if (width > 0 && _state.UseDashes)
                Emit(transform, new Ink(Form.Sector, outer, outer, width, Brush(paint),
                    new Vector3(Mathf.PI, Mathf.PI, 0), _state.Dash.Pattern(radius, true)));
            else
                Emit(transform, new Ink(Form.Disc, outer, outer, width, Brush(paint)));
        }

        public static void Pie(Vector3 center, float radius, float start, float end, Paint paint) =>
            Sector(At(center), radius, 0, start, end, ArcEndCap.None, paint, true);

        public static void Pie(Vector3 center, Quaternion rotation, float radius, float start, float end, Paint paint) =>
            Sector(At(center, rotation), radius, 0, start, end, ArcEndCap.None, paint, true);

        public static void Arc(Vector3 center, float radius, float thickness, float start, float end, ArcEndCap caps, Paint paint) =>
            Sector(At(center), radius, thickness, start, end, caps, paint);

        public static void Arc(Vector3 center, Quaternion rotation, float radius, float thickness, float start, float end, ArcEndCap caps, Paint paint) =>
            Sector(At(center, rotation), radius, thickness, start, end, caps, paint);

        private static void Sector(in Matrix4x4 transform, float radius, float thickness, float start, float end, ArcEndCap caps, Paint paint, bool filled = false)
        {
            float sweep = Mathf.Abs(end - start);
            if (radius <= 0 || sweep < 0.000001f || (!filled && thickness <= 0))
                return;
            if (sweep >= Turn - 0.000001f)
            {
                Circle(transform, radius, thickness, paint, filled);
                return;
            }

            float width = thickness > 0 ? Width(thickness, transform.GetColumn(3)) : 0;
            float outer = radius + width * 0.5f;
            var options = new Vector3((start + end) * 0.5f, sweep * 0.5f, (float)caps);
            var dash = width > 0 && _state.UseDashes ? _state.Dash.Pattern(radius, false) : default;
            Emit(transform, new Ink(Form.Sector, outer, outer, width, Brush(paint), options, dash));
        }

        public static void Rectangle(Vector3 center, Vector2 size, Paint paint) =>
            Box(At(center), size, 0, 0, paint);

        public static void Rectangle(Vector3 center, float width, float height, Paint paint) =>
            Box(At(center), new Vector2(width, height), 0, 0, paint);

        public static void Rectangle(Vector3 center, Vector3 normal, Vector2 size, Paint paint) =>
            Box(At(center, Quaternion.FromToRotation(Vector3.forward, normal)), size, 0, 0, paint);

        public static void Rectangle(Vector3 center, Quaternion rotation, Vector2 size, Paint paint) =>
            Box(At(center, rotation), size, 0, 0, paint);

        public static void Rectangle(Vector3 center, Vector2 size, float corner, Paint paint) =>
            Box(At(center), size, corner, 0, paint);

        public static void Rectangle(Vector3 center, Quaternion rotation, Vector2 size, float corner, Paint paint) =>
            Box(At(center, rotation), size, corner, 0, paint);

        public static void Rectangle(Vector3 center, Quaternion rotation, float width, float height, float corner, Paint paint) =>
            Rectangle(center, rotation, new Vector2(width, height), corner, paint);

        public static void Rectangle(Vector3 origin, Rect rect, float corner, Paint paint) =>
            Box(At(origin + (Vector3)rect.center), rect.size, corner, 0, paint);

        public static void RectangleBorder(Vector3 center, Vector2 size, float thickness, float corner, Paint paint) =>
            Box(At(center), size, corner, thickness, paint, true);

        public static void RectangleBorder(Vector3 origin, Rect rect, float thickness, float corner, Paint paint) =>
            Box(At(origin + (Vector3)rect.center), rect.size, corner, thickness, paint, true);

        public static void RectangleBorder(Vector3 center, Quaternion rotation, float width, float height, float thickness, Paint paint) =>
            Box(At(center, rotation), new Vector2(width, height), 0, thickness, paint, true);

        public static void RectangleBorder(Vector3 center, Quaternion rotation, float width, float height, float thickness, float corner, Paint paint) =>
            Box(At(center, rotation), new Vector2(width, height), corner, thickness, paint, true);

        public static void RectangleBorder(Vector3 center, Quaternion rotation, Vector2 size, float thickness, float corner, Paint paint) =>
            Box(At(center, rotation), size, corner, thickness, paint, true);

        private static void Box(in Matrix4x4 transform, Vector2 size, float corner, float thickness, Paint paint, bool border = false)
        {
            if (size.x <= 0 || size.y <= 0 || (border && thickness <= 0))
                return;
            float stroke = thickness > 0 ? Width(thickness, transform.GetColumn(3)) : 0;
            Emit(transform, new Ink(Form.Box, size.x * 0.5f, size.y * 0.5f, stroke,
                Brush(paint), new Vector3(Mathf.Max(0, corner), 0)));
        }

        public static void Triangle(Vector3 a, Vector3 b, Vector3 c, Paint paint, float roundness = 0)
        {
            var x = b - a;
            var y = c - a;
            var normal = Vector3.Cross(x, y);
            if (normal.sqrMagnitude < 1e-18f)
                return;
            var transform = _state.Matrix * Basis(a, x, y, normal.normalized);
            Emit(transform, new Ink(Form.Triangle, 1, 1, 0, Brush(paint),
                new Vector3(Mathf.Clamp01(roundness), 0)));
        }

        public static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color first, Color second, Color third, Color fourth) =>
            Quad(a, b, c, d, Paint.Corners(first, second, third, fourth));

        public static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Paint paint)
        {
            var x = b - a;
            var y = d - a;
            var transform = _state.Matrix * Basis(a, x, y, Vector3.Cross(x, y).normalized);
            var offset = _state.Matrix.MultiplyVector(c - d - x);
            Emit(transform, new Ink(Form.Quad, 1, 1, 0, Brush(paint), offset: offset));
        }

        public static void Image(Texture texture, Vector3 center, Vector2 size, Color tint)
        {
            if (!texture || size.x <= 0 || size.y <= 0)
                return;
            Emit(At(center), new Ink(Form.Texture, size.x * 0.5f, size.y * 0.5f, 0, tint * _state.Tint), texture: texture);
        }

        public static void Icon(Symbol symbol, Vector3 center, Vector2 size, Paint paint, int points = 5,
            float ratio = 0.45f, float stroke = 0)
        {
            if (size.x <= 0 || size.y <= 0)
                return;
            Emit(At(center), new Ink(Form.Symbol, size.x * 0.5f, size.y * 0.5f,
                stroke > 0 ? Width(stroke, _state.Matrix.MultiplyPoint3x4(center)) : 0, Brush(paint),
                new Vector3((int)symbol, Mathf.Clamp(points, 3, 128), Mathf.Clamp01(ratio))));
        }

        public static void Star(Vector3 center, float radius, int points, float ratio, Paint paint) =>
            Icon(Symbol.Star, center, Vector2.one * (radius * 2), paint, points, ratio);

        public static void RegularPolygon(Vector3 center, float radius, int sides, Paint paint) =>
            Icon(Symbol.RegularPolygon, center, Vector2.one * (radius * 2), paint, sides);

        public static void Ellipse(Vector3 center, Vector2 radii, Paint paint) =>
            Icon(Symbol.Ellipse, center, radii * 2, paint);

        public static void Heart(Vector3 center, Vector2 size, Paint paint) => Icon(Symbol.Heart, center, size, paint);
    }
}
