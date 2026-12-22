using UnityEngine;

namespace Unishape
{
    [AddComponentMenu("Unishape/Triangle")]
    public sealed class Triangle : ShapeRenderer
    {
        public enum TriangleColorMode { Uniform, PerCorner }

        [SerializeField] private Vector3 _a = new(-0.5f, -0.5f);
        [SerializeField] private Vector3 _b = new(0.5f, -0.5f);
        [SerializeField] private Vector3 _c = new(0, 0.5f);
        [SerializeField, Range(0, 1)] private float _roundness;
        [SerializeField] private TriangleColorMode _colorMode;
        [SerializeField] private Color _colorB = Color.white;
        [SerializeField] private Color _colorC = Color.white;

        public Vector3 A { get => _a; set { if (!_a.Equals(value)) { _a = value; Changed(); } } }
        public Vector3 B { get => _b; set { if (!_b.Equals(value)) { _b = value; Changed(); } } }
        public Vector3 C { get => _c; set { if (!_c.Equals(value)) { _c = value; Changed(); } } }
        public float Roundness { get => _roundness; set => Positive(ref _roundness, Mathf.Clamp01(value), false); }
        public TriangleColorMode ColorMode { get => _colorMode; set { _colorMode = value; Changed(false); } }
        public Color ColorA { get => Color; set => Color = value; }
        public Color ColorB { get => _colorB; set { _colorB = value; Changed(false); } }
        public Color ColorC { get => _colorC; set { _colorC = value; Changed(false); } }

        private protected override Ink Describe()
        {
            var paint = _colorMode == TriangleColorMode.PerCorner ? Paint.Corners(Color, _colorB, _colorC, Color) : Fill;
            return new Ink(Form.LocalTriangle, _a.x, _a.y, _a.z, paint, new Vector3(_roundness, _b.x, _b.y),
                new Vector4(_c.x, _c.y, _c.z, _b.z));
        }

        private protected override Bounds Extent()
        {
            var bounds = new Bounds(_a, Vector3.zero);
            bounds.Encapsulate(_b);
            bounds.Encapsulate(_c);
            bounds.Expand(0.001f);
            return bounds;
        }
    }
}
