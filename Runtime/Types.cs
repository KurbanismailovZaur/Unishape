using UnityEngine;

namespace Unishape
{
    /// <summary>Точка внедрения относительно прозрачной геометрии, до постобработки.</summary>
    public enum DrawStage { BeforeTransparents, AfterTransparents }
    public enum BlendMode { Transparent, Opaque, Additive, Multiply, Screen, Premultiplied, Subtract, Darken, Lighten }
    public enum ThicknessSpace { Meters, Pixels, ShortSidePercent }
    public enum LineEndCap { None, Square, Round }
    public enum LineGeometry { Flat2D, Billboard, Volumetric3D }
    public enum PolylineGeometry { Flat2D, Billboard }
    public enum PolylineJoins { Miter, Bevel, Round }
    public enum PolygonTriangulation { Convex, EarClipping }
    public enum ArcEndCap { None, Round }
    public enum DiscType { Disc, Pie, Ring, Arc }
    public enum RectPivot { Corner, Center }
    public enum GradientMode { Solid, Horizontal, Vertical, Radial, Angular, FourCorners }
    public enum DashType { Basic, Round }
    public enum Symbol
    {
        Ellipse, RegularPolygon, Star, Diamond, Heart, Crescent, Cross, Flower, Gear, Superellipse,
        Chevron, Arrow, Trapezoid, Parallelogram, Lens, Capsule
    }
    public enum Solid
    {
        Cuboid, Sphere, Cylinder, Cone, Torus, Capsule, Pyramid, Prism, Octahedron, Frustum, Ellipsoid
    }

    /// <summary>Цвета углов идут от нижнего левого против часовой стрелки.</summary>
    public readonly struct Paint
    {
        public readonly Color A, B, C, D;
        public readonly GradientMode Mode;

        private Paint(GradientMode mode, Color a, Color b, Color c = default, Color d = default)
        {
            Mode = mode;
            A = a;
            B = b;
            C = c;
            D = d;
        }

        public static Paint Horizontal(Color left, Color right) => new(GradientMode.Horizontal, left, right);
        public static Paint Vertical(Color bottom, Color top) => new(GradientMode.Vertical, bottom, top);
        public static Paint Radial(Color center, Color edge) => new(GradientMode.Radial, center, edge);
        public static Paint Angular(Color start, Color end) => new(GradientMode.Angular, start, end);
        public static Paint Corners(Color a, Color b, Color c, Color d) => new(GradientMode.FourCorners, a, b, c, d);
        public static implicit operator Paint(Color color) => new(GradientMode.Solid, color, default);
        public static implicit operator Paint(Color32 color) => (Color)color;

        internal Paint Tint(Color multiplier) => new(Mode, A * multiplier, B * multiplier, C * multiplier, D * multiplier);
    }

    public readonly struct DashStyle
    {
        public readonly DashType Type;
        public readonly float Length, Gap, Offset;

        internal Vector4 Pattern(float radius, bool closed)
        {
            if (radius <= 0 || Gap <= 0)
                return default;
            float period = Length + Gap;
            float scale = 1;
            if (closed)
            {
                float cycles = 2 * Mathf.PI * radius / period;
                scale = cycles / Mathf.Max(1f, Mathf.Round(cycles));
            }
            return new Vector4(Length * scale, period * scale, Offset, (int)Type);
        }

        public DashStyle(float length, float gap, float offset = 0, DashType type = DashType.Basic)
        {
            Type = type;
            Length = Mathf.Max(0, length);
            Gap = Mathf.Max(0, gap);
            Offset = offset;
        }
    }
}
